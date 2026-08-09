using Application.Common;
using Microsoft.AspNetCore.Http;

namespace Application.Interface
{
    public interface IFileStorageService
    {
        Task<FileStorageResult> UploadAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default);

        Task<Stream?> GetAsync(
            string storageKey,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default);
    }
}
