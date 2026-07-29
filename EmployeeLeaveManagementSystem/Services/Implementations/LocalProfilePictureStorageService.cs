using EmployeeLeaveManagementSystem.Configuration;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class LocalProfilePictureStorageService : IProfilePictureStorageService
{
    private readonly string _root;
    public LocalProfilePictureStorageService(IWebHostEnvironment environment, IOptions<DocumentStorageOptions> options)
    {
        var documentRoot = Path.IsPathRooted(options.Value.StoragePath)
            ? options.Value.StoragePath
            : Path.Combine(environment.ContentRootPath, options.Value.StoragePath);
        _root = Path.Combine(documentRoot, "profile-pictures");
        Directory.CreateDirectory(_root);
    }
    public async Task<(string StoredFileName, string RelativePath)> SaveAsync(IFormFile file, int userId, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{extension}";
        var relativeDirectory = userId.ToString();
        var directory = Path.Combine(_root, relativeDirectory);
        Directory.CreateDirectory(directory);
        var relativePath = Path.Combine(relativeDirectory, storedName);
        await using var stream = new FileStream(Path.Combine(_root, relativePath), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await file.CopyToAsync(stream, cancellationToken);
        return (storedName, relativePath);
    }
    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        Stream stream = new FileStream(Resolve(relativePath), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return Task.FromResult(stream);
    }
    public Task DeleteAsync(string? relativePath, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(relativePath)) { var path = Resolve(relativePath); if (File.Exists(path)) File.Delete(path); }
        return Task.CompletedTask;
    }
    private string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relativePath));
        var root = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid profile picture path.");
        return full;
    }
}
