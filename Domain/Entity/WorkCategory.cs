namespace Domain.Entity
{
    public class WorkCategory : Base
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public Guid OrganizationId { get; set; }
        public Organization Organization { get; set; } = null!;
        public List<WorkTemplate> WorkTemplates { get; set; } = [];
    }
}
