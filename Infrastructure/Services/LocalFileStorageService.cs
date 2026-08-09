using Application.Common;
using Application.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly FileStorageOptions _options;
        private readonly string _rootPath;

        public LocalFileStorageService(IOptions<FileStorageOptions> options)
        {
            _options = options.Value;
            var configuredRoot = string.IsNullOrWhiteSpace(_options.RootPath)
                ? "uploads"
                : _options.RootPath.Trim();

            _rootPath = Path.IsPathRooted(configuredRoot)
                ? configuredRoot
                : Path.Combine(Directory.GetCurrentDirectory(), configuredRoot);
        }

        public async Task<FileStorageResult> UploadAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var originalFileName = Path.GetFileName(file.FileName);
            var safeFolder = NormalizeRelativePath(folder);
            var storageFileName = $"{Guid.NewGuid()}{extension}";
            var storageKey = NormalizeRelativePath(Path.Combine(safeFolder, storageFileName));
            var physicalPath = GetPhysicalPath(storageKey);
            var directory = Path.GetDirectoryName(physicalPath)
                ?? throw new InvalidOperationException("Cannot resolve upload directory.");

            Directory.CreateDirectory(directory);

            await using var stream = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write);
            await file.CopyToAsync(stream, cancellationToken);

            return new FileStorageResult
            {
                OriginalFileName = originalFileName,
                StorageKey = storageKey,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType,
                FileSize = file.Length
            };
        }

        public Task<Stream?> GetAsync(string storageKey, CancellationToken cancellationToken = default)
        {
            var physicalPath = GetPhysicalPath(storageKey);
            if (!File.Exists(physicalPath))
            {
                return Task.FromResult<Stream?>(null);
            }

            Stream stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
        {
            var physicalPath = GetPhysicalPath(storageKey);
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }

            return Task.CompletedTask;
        }

        private string GetPhysicalPath(string storageKey)
        {
            var safeKey = NormalizeRelativePath(storageKey);
            var physicalPath = Path.GetFullPath(Path.Combine(_rootPath, safeKey));
            var rootPath = Path.GetFullPath(_rootPath);

            if (!physicalPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid storage path.");
            }

            return physicalPath;
        }

        private static string NormalizeRelativePath(string value)
        {
            var normalized = value
                .Replace('\\', '/')
                .Trim()
                .TrimStart('/');

            if (string.IsNullOrWhiteSpace(normalized)
                || normalized.Contains("..", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Invalid storage key.");
            }

            return normalized;
        }
    }
}
