using Dapper;
using Fundwise.Data;
using Fundwise.Models;
using Fundwise.Models.Interfaces;

namespace Fundwise.Models.Repositories
{
    public class MiniAccountRepository : IMiniAccountRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public MiniAccountRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<MiniAccount>> GetByAccountIdAsync(
            int accountId)
        {
            const string sql = @"
                SELECT Id, AccountId, Name, Tag, Description,
                       Budget, Balance, IsDeleted, CreatedAt
                FROM MiniAccounts
                WHERE AccountId = @AccountId
                  AND IsDeleted = 0
                ORDER BY CreatedAt DESC;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<MiniAccount>(
                sql,
                new { AccountId = accountId }
            );
        }

        public async Task<MiniAccount?> GetByIdAsync(
            int miniAccountId, int accountId)
        {
            const string sql = @"
                SELECT Id, AccountId, Name, Tag, Description,
                       Budget, Balance, IsDeleted, CreatedAt
                FROM MiniAccounts
                WHERE Id = @Id
                  AND AccountId = @AccountId
                  AND IsDeleted = 0;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<MiniAccount>(
                sql,
                new
                {
                    Id = miniAccountId,
                    AccountId = accountId
                }
            );
        }

        public async Task<int> CreateAsync(MiniAccount miniAccount)
        {
            const string sql = @"
                INSERT INTO MiniAccounts
                (
                    AccountId, Name, Tag, Description,
                    Budget, Balance, IsDeleted, CreatedAt
                )
                VALUES
                (
                    @AccountId, @Name, @Tag, @Description,
                    @Budget, @Balance, @IsDeleted, @CreatedAt
                );

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.ExecuteScalarAsync<int>(
                sql,
                miniAccount
            );
        }

        public async Task<bool> UpdateAsync(MiniAccount miniAccount)
        {
            const string sql = @"
                UPDATE MiniAccounts
                SET Name = @Name,
                    Tag = @Tag,
                    Description = @Description,
                    Budget = @Budget,
                    Balance = @Balance
                WHERE Id = @Id
                  AND AccountId = @AccountId
                  AND IsDeleted = 0;";

            using var connection = _connectionFactory.CreateConnection();

            int rows = await connection.ExecuteAsync(sql, miniAccount);

            return rows == 1;
        }

        public async Task<bool> SoftDeleteAsync(
            int miniAccountId, int accountId)
        {
            const string sql = @"
                UPDATE MiniAccounts
                SET IsDeleted = 1
                WHERE Id = @Id
                  AND AccountId = @AccountId
                  AND IsDeleted = 0;";

            using var connection = _connectionFactory.CreateConnection();

            int rows = await connection.ExecuteAsync(
                sql,
                new
                {
                    Id = miniAccountId,
                    AccountId = accountId
                }
            );

            return rows == 1;
        }
    }
}