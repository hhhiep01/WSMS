using Application.Request.Common;

namespace Application.Request.Role
{
    public class RoleQueryRequest : PagedQueryRequest
    {
        public bool? IsActive { get; set; }
    }
}
