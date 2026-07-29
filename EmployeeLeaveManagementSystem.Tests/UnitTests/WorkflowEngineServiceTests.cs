using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class WorkflowEngineServiceTests
{
    [Fact]
    public async Task CreateWorkflow_ShouldCreateMultiLevelWorkflow()
    {
        var context = TestDbContextFactory.Create();
        var delegation = new Mock<IApprovalDelegationService>();
        var audit = new Mock<IAuditService>();
        var service = new WorkflowEngineService(context, delegation.Object, audit.Object, new Mock<ILogger<WorkflowEngineService>>().Object, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        var result = await service.CreateWorkflowAsync(new CreateWorkflowConfigurationRequest
        {
            WorkflowName = "IT CL Approval",
            ScopeType = "Department",
            DepartmentId = 1,
            LeaveType = "CL",
            Steps = new List<WorkflowStepRequest>
            {
                new() { LevelNumber = 1, ApproverType = "Manager" },
                new() { LevelNumber = 2, ApproverType = "Role", ApproverRole = "Admin" }
            }
        });

        Assert.Equal(2, result.Steps.Count);
        Assert.Equal("Department", result.ScopeType);
    }

    [Fact]
    public async Task GetActiveWorkflow_ShouldPreferDepartmentWorkflow()
    {
        var context = TestDbContextFactory.Create();
        var delegation = new Mock<IApprovalDelegationService>();
        var audit = new Mock<IAuditService>();
        var service = new WorkflowEngineService(context, delegation.Object, audit.Object, new Mock<ILogger<WorkflowEngineService>>().Object, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        await service.CreateWorkflowAsync(new CreateWorkflowConfigurationRequest
        {
            WorkflowName = "Organization Workflow",
            ScopeType = "Organization",
            LeaveType = "CL",
            Steps = new List<WorkflowStepRequest> { new() { LevelNumber = 1, ApproverType = "Manager" } }
        });

        await service.CreateWorkflowAsync(new CreateWorkflowConfigurationRequest
        {
            WorkflowName = "Department Workflow",
            ScopeType = "Department",
            DepartmentId = 1,
            LeaveType = "CL",
            Steps = new List<WorkflowStepRequest> { new() { LevelNumber = 1, ApproverType = "Role", ApproverRole = "Admin" } }
        });

        var active = await service.GetActiveWorkflowAsync(1, "CL");

        Assert.NotNull(active);
        Assert.Equal("Department Workflow", active!.WorkflowName);
    }
}
