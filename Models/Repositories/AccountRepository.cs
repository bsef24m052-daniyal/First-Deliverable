using Dapper;
using Fundwise.Data;
using Fundwise.Models;
using Fundwise.Models.Interfaces;

namespace Fundwise.Models.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public AccountRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<Account?> GetByUserIdAsync(string userId)
        {
            const string sql = @"
                SELECT
                    Id,
                    UserId,
                    AccountNumber,
                    HolderName,
                    Balance,
                    CreatedAt
                FROM Accounts
                WHERE UserId = @UserId;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<Account>(
                sql,
                new { UserId = userId }
            );
        }

        public async Task<Account?> GetByAccountIdAsync(int accountId)
        {
            const string sql = @"
                SELECT
                    Id,
                    UserId,
                    AccountNumber,
                    HolderName,
                    Balance,
                    CreatedAt
                FROM Accounts
                WHERE Id = @AccountId;";

            using var connection = _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<Account>(
                sql,
                new { AccountId = accountId }
            );
        }
    }
}