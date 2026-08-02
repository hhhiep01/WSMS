namespace Application.Request.UserAccount
{
    public class VerificationEmailRequest
    {
        public int UserId { get; set; }
        public string VerificationCode { get; set; } = string.Empty;
    }
}
