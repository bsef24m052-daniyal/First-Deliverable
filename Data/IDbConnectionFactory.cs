using System.Data;

namespace Fundwise.Data
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}