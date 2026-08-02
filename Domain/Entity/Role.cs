namespace Domain.Entity
{
    public class Role : Base
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<UserAccount> UserAccounts { get; set; } = [];
    }
}
