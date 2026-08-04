namespace Application.Request.UserAccount
{
    public class CreateUserAccountRequest
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string Password { get; set; } = string.Empty;
        public Guid? RoleId { get; set; }
        public Guid? OrganizationId { get; set; }
    }
}
