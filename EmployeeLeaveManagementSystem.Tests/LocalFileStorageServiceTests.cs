using EmployeeLeaveManagementSystem.Configuration;
using EmployeeLeaveManagementSystem.Services.Implementations;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests;

public class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "leave-doc-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SaveAsync_ShouldGenerateUniqueNameAndPersistFile()
    {
        Directory.CreateDirectory(_root);
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(_root);
        environment.SetupGet(x => x.ContentRootFileProvider).Returns(new PhysicalFileProvider(_root));
        var service = new LocalFileStorageService(environment.Object, Options.Create(new DocumentStorageOptions { StoragePath = "docs" }));
        await using var content = new MemoryStream("test document"u8.ToArray());
        var file = new FormFile(content, 0, content.Length, "file", "certificate.pdf") { Headers = new HeaderDictionary(), ContentType = "application/pdf" };

        var saved = await service.SaveAsync(file, 101);

        saved.StoredFileName.Should().EndWith(".pdf").And.NotBe("certificate.pdf");
        (await service.ExistsAsync(saved.RelativePath)).Should().BeTrue();
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}
