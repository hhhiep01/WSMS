namespace Domain.Entity
{
    public class Role : Base
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<UserAccount> UserAccounts { get; set; } = [];
    }
}
