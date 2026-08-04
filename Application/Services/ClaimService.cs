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
            var tokenUserId = _httpContextAccessor.HttpContext!.User.FindFirst("UserId");
            var tokenUserRole = _httpContextAccessor.HttpContext!.User.FindFirst("Role");
            var tokenUserName = _httpContextAccessor.HttpContext!.User.FindFirst("FullName");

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
