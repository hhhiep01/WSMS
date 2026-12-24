using Application.Request.PriceItem;
using Application.Response;

namespace Application.Interface;

public interface IPriceItemService
{
    Task<ApiResponse> GetAllAsync(PriceItemQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreatePriceItemRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdatePriceItemRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}
