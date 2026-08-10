using Application.Request.CommonCriterion;
using Application.Response;

namespace Application.Interface
{
    public interface ICommonCriterionService
    {
        Task<ApiResponse> GetAllAsync(CommonCriterionQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateCommonCriterionRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateCommonCriterionRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}
