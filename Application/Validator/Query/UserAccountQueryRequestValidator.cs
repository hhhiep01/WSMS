using Application.Request.UserAccount;

namespace Application.Validator.Query
{
    public class UserAccountQueryRequestValidator : PagedQueryRequestValidator<UserAccountQueryRequest>
    {
        public UserAccountQueryRequestValidator()
        {
            ValidateOptionalId(x => x.RoleId);
        }
    }
}
