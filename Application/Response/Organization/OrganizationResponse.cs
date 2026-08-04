namespace Application.Response.Organization
{
    public class OrganizationResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public static OrganizationResponse FromEntity(Domain.Entity.Organization organization)
        {
            return new OrganizationResponse
            {
                Id = organization.Id,
                Code = organization.Code,
                Name = organization.Name,
                CreatedDate = organization.CreatedDate,
                ModifiedDate = organization.ModifiedDate
            };
        }
    }
}
