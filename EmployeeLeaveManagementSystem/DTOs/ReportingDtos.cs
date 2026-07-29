using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class ReportFilterRequest
{
    [Required]
    public DateTime FromDate { get; set; }
    [Required]
    public DateTime ToDate { get; set; }
    public int? DepartmentId { get; set; }
    public int? EmployeeId { get; set; }
    [MaxLength(20)]
    public string? LeaveType { get; set; }
}

public class GenerateReportRequest : ReportFilterRequest
{
    [Required, MaxLength(80)]
    public string ReportType { get; set; } = string.Empty;
    [Required, RegularExpression("^(csv|xlsx)$", ErrorMessage = "Format must be csv or xlsx.")]
    public string Format { get; set; } = "xlsx";
}

public class GeneratedReportResponse
{
    public long GeneratedReportId { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public string ReportType { get; set; } = string.Empty;
    public int? GeneratedBy { get; set; }
    public string? GeneratedByName { get; set; }
    public string GeneratedAt { get; set; } = string.Empty;
    public string ReportingPeriod { get; set; } = string.Empty;
    public string FileFormat { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string GenerationMode { get; set; } = string.Empty;
    public long? FileSizeBytes { get; set; }
    public string? FailureReason { get; set; }
}

public class PagedReportHistoryResponse
{
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public IReadOnlyList<GeneratedReportResponse> Items { get; set; } = Array.Empty<GeneratedReportResponse>();
}

public class ReportDownloadResult
{
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}

public class AdminDashboardResponse
{
    public OrganizationLeaveSummary OrganizationLeaveSummary { get; set; } = new();
    public IReadOnlyList<DepartmentLeaveStatistic> DepartmentWiseLeaveStatistics { get; set; } = Array.Empty<DepartmentLeaveStatistic>();
    public PendingApprovalOverview PendingApprovalOverview { get; set; } = new();
    public IReadOnlyList<MonthlyLeaveTrend> MonthlyLeaveTrends { get; set; } = Array.Empty<MonthlyLeaveTrend>();
    public string GeneratedAt { get; set; } = string.Empty;
}

public class OrganizationLeaveSummary
{
    public int ActiveEmployees { get; set; }
    public int TotalRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int PendingRequests { get; set; }
    public int RejectedRequests { get; set; }
    public decimal ApprovedLeaveDays { get; set; }
}

public class DepartmentLeaveStatistic
{
    public int? DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int TotalRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int PendingRequests { get; set; }
    public decimal ApprovedLeaveDays { get; set; }
}

public class PendingApprovalOverview
{
    public int TotalPending { get; set; }
    public int PendingLevel1 { get; set; }
    public int PendingHigherLevels { get; set; }
    public int OlderThanThreeDays { get; set; }
}

public class MonthlyLeaveTrend
{
    public string Month { get; set; } = string.Empty;
    public int Submitted { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public decimal ApprovedDays { get; set; }
}

public class ManagerDashboardResponse
{
    public TeamLeaveStatus TeamLeaveStatus { get; set; } = new();
    public IReadOnlyList<UpcomingLeaveItem> UpcomingEmployeeLeaves { get; set; } = Array.Empty<UpcomingLeaveItem>();
    public IReadOnlyList<PendingApprovalItem> PendingApprovals { get; set; } = Array.Empty<PendingApprovalItem>();
    public IReadOnlyList<TeamLeaveBalanceItem> TeamLeaveBalanceSummary { get; set; } = Array.Empty<TeamLeaveBalanceItem>();
    public string GeneratedAt { get; set; } = string.Empty;
}

public class TeamLeaveStatus
{
    public int TeamMembers { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedCurrentMonth { get; set; }
    public int EmployeesCurrentlyOnLeave { get; set; }
}

public class UpcomingLeaveItem
{
    public int LeaveId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
}

public class PendingApprovalItem : UpcomingLeaveItem
{
    public string Status { get; set; } = string.Empty;
    public int CurrentLevel { get; set; }
}

public class TeamLeaveBalanceItem
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public decimal AvailableBalance { get; set; }
    public decimal Used { get; set; }
}

public class EmployeeDashboardResponse
{
    public IReadOnlyList<LeaveBalanceResponse> LeaveBalance { get; set; } = Array.Empty<LeaveBalanceResponse>();
    public IReadOnlyList<LeaveHistoryResponse> LeaveHistory { get; set; } = Array.Empty<LeaveHistoryResponse>();
    public IReadOnlyList<UpcomingLeaveItem> UpcomingApprovedLeaves { get; set; } = Array.Empty<UpcomingLeaveItem>();
    public IReadOnlyList<NotificationResponse> RecentNotifications { get; set; } = Array.Empty<NotificationResponse>();
    public string GeneratedAt { get; set; } = string.Empty;
}
