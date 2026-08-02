namespace Application.Request.UserAccount
{
    public class CreateUserAccountRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string Password { get; set; } = string.Empty;
        public string? ImgUrl { get; set; }
        public int? RoleId { get; set; }
    }
}
