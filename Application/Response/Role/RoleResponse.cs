namespace Application.Response.Role
{
    public class RoleResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public static RoleResponse FromEntity(Domain.Entity.Role role)
        {
            return new RoleResponse
            {
                Id = role.Id,
                Code = role.Code,
                Name = role.Name,
                CreatedDate = role.CreatedDate,
                ModifiedDate = role.ModifiedDate
            };
        }
    }
}
