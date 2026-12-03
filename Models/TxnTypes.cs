
namespace Fundwise.Models
{
    public static class TxnTypes
    {
        public const string Send = "Send";
        public const string Receive = "Receive";
        public const string Bill = "Bill";
        public const string TopUp = "TopUp";
        public static readonly string[] All = { Send, Receive, Bill, TopUp };
    }
}
