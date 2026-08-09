using Application.Request.Common;

namespace Application.Request.UserAccount
{
    public class UserAccountQueryRequest : PagedQueryRequest
    {
        public Guid? RoleId { get; set; }
        public Guid? OrganizationId { get; set; }
    }
}
