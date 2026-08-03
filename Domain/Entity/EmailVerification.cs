namespace Domain.Entity
{
    public class EmailVerification
    {
        public Guid Id { get; set; }
        public string VerificationCode { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }
        public Guid UserId { get; set; }
        public UserAccount User { get; set; } = null!;
    }
}
