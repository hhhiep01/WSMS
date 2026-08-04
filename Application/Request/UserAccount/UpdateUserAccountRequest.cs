namespace Application.Request.UserAccount
{
    public class UpdateUserAccountRequest
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public Guid? RoleId { get; set; }
        public Guid? OrganizationId { get; set; }
    }
}
