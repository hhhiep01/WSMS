namespace Application.Request.Organization
{
    public class CreateOrganizationRequest
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid? ParentId { get; set; }
    }
}
