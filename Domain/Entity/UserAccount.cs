namespace Domain.Entity
{
    public class UserAccount : Base
    {
        public Guid Id { get; set; }
        public byte[] PasswordHash { get; set; } = [];
        public byte[] PasswordSalt { get; set; } = [];
        public bool MustChangePassword { get; set; }
        public DateTime? PasswordChangedAt { get; set; }
        public int TokenVersion { get; set; }
        public string? FullName { get; set; }
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime? LastLoginAt { get; set; }
        public Guid? RoleId { get; set; }
        public Role? Role { get; set; }
    }
}
