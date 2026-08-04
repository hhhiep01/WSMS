namespace Application.Interface
{
    public interface IClaimService
    {
        ClaimDTO GetUserClaim();
    }

    public class ClaimDTO
    {
        public Guid Id { get; set; }
        public string? Role { get; set; }
        public string? Name { get; set; }
    }
}
