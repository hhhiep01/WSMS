using Application.Interface;
using Microsoft.AspNetCore.Http;

namespace Application.Services
{
    public class ClaimService : IClaimService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ClaimService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public ClaimDTO GetUserClaim()
        {
            var httpContext = _httpContextAccessor.HttpContext
                ?? throw new ArgumentNullException("HttpContext can not be found!");

            var tokenUserId = httpContext.User.FindFirst("UserId");
            var tokenUserRole = httpContext.User.FindFirst("Role");
            var tokenUserName = httpContext.User.FindFirst("FullName");

            if (tokenUserId == null)
            {
                throw new ArgumentNullException("UserId can not be found!");
            }

            return new ClaimDTO
            {
                Id = Guid.Parse(tokenUserId.Value),
                Role = tokenUserRole?.Value,
                Name = tokenUserName?.Value
            };
        }
    }
}
