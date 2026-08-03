namespace Application.Request.UserAccount
{
    public class VerificationEmailRequest
    {
        public Guid UserId { get; set; }
        public string VerificationCode { get; set; } = string.Empty;
    }
}
