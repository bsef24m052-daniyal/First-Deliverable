namespace Fundwise.Models
{
    public class OpResult
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = "";

        public static OpResult Success(string message)
        {
            return new OpResult { Ok = true, Message = message };
        }

        public static OpResult Fail(string message)
        {
            return new OpResult { Ok = false, Message = message };
        }
    }
}