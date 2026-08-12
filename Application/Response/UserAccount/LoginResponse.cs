namespace Application.Response.UserAccount
{
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public bool MustChangePassword { get; set; }
    }
}
