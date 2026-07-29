using EmployeeLeaveManagementSystem.Helpers;
using Xunit;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class Task10InfrastructureTests
{
    [Fact]
    public void ApiResponse_Ok_ContainsStandardFields()
    {
        CorrelationContext.Current = "test-correlation";
        var response = ApiResponse<string>.Ok("value", "Completed");
        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Completed", response.Message);
        Assert.Equal("value", response.Data);
        Assert.Equal("test-correlation", response.CorrelationId);
        Assert.True(response.Timestamp <= DateTime.UtcNow);
        CorrelationContext.Current = null;
    }

    [Fact]
    public void ApiResponse_Fail_ContainsFieldErrors()
    {
        var errors = new List<ApiError> { new() { Field = "email", Messages = new() { "Email is required." } } };
        var response = ApiResponse<object>.Fail("Validation failed.", 400, errors);
        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Single(response.Errors!);
        Assert.Equal("email", response.Errors![0].Field);
    }

    [Fact]
    public void PagedResponse_AppliesPageSizeAndMetadata()
    {
        var response = PagedResponse<int>.Create(Enumerable.Range(1, 25), 2, 10);
        Assert.Equal(10, response.Items.Count);
        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
        Assert.True(response.HasPreviousPage);
        Assert.True(response.HasNextPage);
        Assert.Equal(11, response.Items.First());
    }
}
