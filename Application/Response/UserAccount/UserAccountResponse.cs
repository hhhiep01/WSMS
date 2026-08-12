using Application.Response.Organization;
using Application.Response.Role;

namespace Application.Response.UserAccount
{
    public class UserAccountResponse
    {
        public Guid Id { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public RoleResponse? Role { get; set; }
        public OrganizationResponse? Organization { get; set; }
        public bool MustChangePassword { get; set; }
        public DateTime? PasswordChangedAt { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public static UserAccountResponse FromEntity(Domain.Entity.UserAccount user)
        {
            return new UserAccountResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role == null ? null : RoleResponse.FromEntity(user.Role),
                Organization = user.Organization == null ? null : OrganizationResponse.FromEntity(user.Organization),
                MustChangePassword = user.MustChangePassword,
                PasswordChangedAt = user.PasswordChangedAt,
                CreatedDate = user.CreatedDate,
                ModifiedDate = user.ModifiedDate
            };
        }
    }
}
