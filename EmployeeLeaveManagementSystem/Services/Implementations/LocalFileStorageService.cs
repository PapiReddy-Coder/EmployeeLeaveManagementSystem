using EmployeeLeaveManagementSystem.Configuration;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _root;
    public LocalFileStorageService(IWebHostEnvironment environment, IOptions<DocumentStorageOptions> options)
    {
        var configured = options.Value.StoragePath;
        _root = Path.IsPathRooted(configured) ? configured : Path.Combine(environment.ContentRootPath, configured);
        Directory.CreateDirectory(_root);
    }

    public async Task<(string StoredFileName, string RelativePath)> SaveAsync(IFormFile file, int leaveId, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{extension}";
        var relativeDirectory = Path.Combine(leaveId.ToString(), DateTime.UtcNow.ToString("yyyyMM"));
        var directory = Path.Combine(_root, relativeDirectory);
        Directory.CreateDirectory(directory);
        var fullPath = Path.Combine(directory, storedName);
        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await file.CopyToAsync(stream, cancellationToken);
        return (storedName, Path.Combine(relativeDirectory, storedName));
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult(File.Exists(Resolve(relativePath)));

    private string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relativePath));
        var root = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid storage path.");
        return full;
    }
}
