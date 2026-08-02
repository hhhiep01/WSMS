namespace Application.Request.UserAccount
{
    public class UpdateUserAccountRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public bool IsEmailVerified { get; set; }
        public string? ImgUrl { get; set; }
        public int? RoleId { get; set; }
    }
}
