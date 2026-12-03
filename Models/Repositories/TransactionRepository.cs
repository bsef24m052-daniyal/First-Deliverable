using Dapper;
using Fundwise.Data;
using Fundwise.Models;
using Fundwise.Models.Interfaces;

namespace Fundwise.Models.Repositories
{
    public class TransactionRepository : ITransactionRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public TransactionRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<BankTransaction>>
            GetRecentByAccountIdAsync(int accountId, int count)
        {
            const string sql = @"
                SELECT TOP (@Count)
                    Id,
                    AccountId,
                    MiniAccountId,
                    Type,
                    IsCredit,
                    Amount,
                    Counterparty,
                    Reference,
                    Category,
                    Note,
                    CreatedAt,
                    MiniAccountName
                FROM Transactions
                WHERE AccountId = @AccountId
                ORDER BY CreatedAt DESC;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<BankTransaction>(
                sql,
                new
                {
                    AccountId = accountId,
                    Count = count
                }
            );
        }

        public async Task<IEnumerable<BankTransaction>>
            GetByAccountIdAsync(int accountId)
        {
            const string sql = @"
                SELECT
                    Id,
                    AccountId,
                    MiniAccountId,
                    Type,
                    IsCredit,
                    Amount,
                    Counterparty,
                    Reference,
                    Category,
                    Note,
                    CreatedAt,
                    MiniAccountName
                FROM Transactions
                WHERE AccountId = @AccountId
                ORDER BY CreatedAt DESC;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<BankTransaction>(
                sql,
                new { AccountId = accountId }
            );
        }
        public async Task<bool> ApplyMovementAsync(WalletMovement movement, decimal overdraftLimit)
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                int updated;
                if (movement.MiniAccountId.HasValue)
                {
                    const string updateMini = @"UPDATE MiniAccounts
                        SET Balance = Balance + @Delta
                        WHERE Id = @MiniAccountId AND AccountId = @AccountId AND IsDeleted = 0
                          AND (@IsCredit = 1 OR Balance + @Delta >= -@OverdraftLimit);";
                    updated = await connection.ExecuteAsync(updateMini, new
                    {
                        movement.MiniAccountId, movement.AccountId,
                        Delta = movement.IsCredit ? movement.Amount : -movement.Amount,
                        movement.IsCredit, OverdraftLimit = overdraftLimit
                    }, transaction);
                    if (updated == 1)
                    {
                        const string updateMain = @"UPDATE Accounts SET Balance = Balance + @Delta
                            WHERE Id = @AccountId AND (@IsCredit = 1 OR Balance >= @Amount)
                              AND (@IsCredit = 1 OR Balance - @Amount >= (SELECT COALESCE(SUM(CASE WHEN Balance > 0 THEN Balance ELSE 0 END), 0)
                                  FROM MiniAccounts WHERE AccountId = @AccountId AND IsDeleted = 0 AND Id <> @MiniAccountId));";
                        updated = await connection.ExecuteAsync(updateMain, new
                        {
                        movement.AccountId,
                            movement.MiniAccountId,
                            Delta = movement.IsCredit ? movement.Amount : -movement.Amount,
                            movement.Amount, movement.IsCredit
                        }, transaction);
                    }
                }
                else if (movement.IsCredit)
                {
                    const string updateMain = @"UPDATE Accounts SET Balance = Balance + @Amount WHERE Id = @AccountId;";
                    updated = await connection.ExecuteAsync(updateMain, new { movement.Amount, movement.AccountId }, transaction);
                }
                else
                {
                    const string updateMain = @"UPDATE Accounts SET Balance = Balance - @Amount
                    WHERE Id = @AccountId AND Balance >= @Amount
                      AND Balance - @Amount >= (SELECT COALESCE(SUM(CASE WHEN Balance > 0 THEN Balance ELSE 0 END), 0)
                          FROM MiniAccounts WHERE AccountId = @AccountId AND IsDeleted = 0);";
                    updated = await connection.ExecuteAsync(updateMain, new { movement.Amount, movement.AccountId }, transaction);
                }

                if (updated != 1) { transaction.Rollback(); return false; }

                const string insertTxn = @"INSERT INTO Transactions
                    (AccountId, MiniAccountId, Type, IsCredit, Amount, Counterparty, Reference, Category, Note, CreatedAt, MiniAccountName)
                    VALUES (@AccountId, @MiniAccountId, @Type, @IsCredit, @Amount, @Counterparty, @Reference, @Category, @Note, @CreatedAt, @MiniAccountName);";
                await connection.ExecuteAsync(insertTxn, new
                {
                    movement.AccountId, movement.MiniAccountId, movement.Type, movement.IsCredit, movement.Amount,
                    movement.Counterparty, movement.Reference, movement.Category, movement.Note, CreatedAt = DateTime.UtcNow,
                    MiniAccountName = movement.MiniAccountName
                }, transaction);
                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

    }
}