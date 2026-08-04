using Application.Response.Organization;

namespace Application.Response.WorkCategory
{
    public class WorkCategoryResponse
    {
        public Guid Id { get; set; }
        public OrganizationResponse? Organization { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
