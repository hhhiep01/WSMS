using Application.Request.Organization;
using Application.Response;

namespace Application.Interface
{
    public interface IOrganizationService
    {
        Task<ApiResponse> GetAllAsync(OrganizationQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateOrganizationRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateOrganizationRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}
