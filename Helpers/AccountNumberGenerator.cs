
using System.Security.Cryptography;

namespace Fundwise.Helpers
{
    public static class AccountNumberGenerator
    {
        public static string Generate()
        {
            return RandomNumberGenerator.GetInt32(1000000000, 2000000000)
                .ToString();
        }
    }
}
