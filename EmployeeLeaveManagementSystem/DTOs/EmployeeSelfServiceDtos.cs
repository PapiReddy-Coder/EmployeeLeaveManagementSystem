using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class EmployeeProfileResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string OfficialEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? ProfilePictureUrl { get; set; }
}

public class UpdatePersonalInformationRequest
{
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [MaxLength(100)]
    public string? EmergencyContactName { get; set; }
}

public class UpdateContactInformationRequest
{
    [RegularExpression(
        @"^[0-9+()\-\s]{7,20}$",
        ErrorMessage = "Phone number format is invalid.")]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [RegularExpression(
        @"^[0-9+()\-\s]{7,20}$",
        ErrorMessage = "Emergency contact phone format is invalid.")]
    public string? EmergencyContactPhone { get; set; }
}

public class EmploymentDetailsResponse
{
    public int EmployeeId { get; set; }
    public string? EmployeeCode { get; set; }
    public string OfficialEmail { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Designation { get; set; }
    public string? Manager { get; set; }
    public DateTime? DateOfJoining { get; set; }
    public string? EmploymentType { get; set; }
    public string? WorkLocation { get; set; }
    public string Role { get; set; } = string.Empty;
    public string EmploymentStatus { get; set; } = string.Empty;
}

public class SelfServiceDashboardResponse
{
    public List<DashboardLeaveBalanceItem> LeaveBalanceSummary { get; set; } = new();

    public List<DashboardLeaveItem> RecentLeaveRequests { get; set; } = new();

    public List<DashboardLeaveItem> PendingLeaveRequests { get; set; } = new();

    public List<DashboardLeaveItem> UpcomingApprovedLeaves { get; set; } = new();

    public List<DashboardNotificationItem> RecentNotifications { get; set; } = new();

    public List<SelfServicePendingApprovalItem> PendingApprovals { get; set; } = new();
}

public class DashboardLeaveBalanceItem
{
    public string LeaveType { get; set; } = string.Empty;
    public decimal TotalCredited { get; set; }
    public decimal Used { get; set; }
    public decimal AvailableBalance { get; set; }
}

public class DashboardLeaveItem
{
    public int LeaveId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; }
}

public class DashboardNotificationItem
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class SelfServicePendingApprovalItem
{
    public int LeaveId { get; set; }
    public int EmployeeUserId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int ApprovalLevel { get; set; }
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(
        nameof(NewPassword),
        ErrorMessage = "Password confirmation must match the new password.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class EmployeeProfileSettingsResponse
{
    public string Language { get; set; } = "en";
    public string TimeZone { get; set; } = "UTC";
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string Theme { get; set; } = "System";
}

public class UpdateEmployeeProfileSettingsRequest
{
    [Required]
    [MaxLength(20)]
    public string Language { get; set; } = "en";

    [Required]
    [MaxLength(100)]
    public string TimeZone { get; set; } = "UTC";

    [Required]
    [RegularExpression(
        @"^(dd-MM-yyyy|MM-dd-yyyy|yyyy-MM-dd)$",
        ErrorMessage = "Unsupported date format.")]
    public string DateFormat { get; set; } = "dd-MM-yyyy";

    [Required]
    [RegularExpression(
        @"^(Light|Dark|System)$",
        ErrorMessage = "Theme must be Light, Dark, or System.")]
    public string Theme { get; set; } = "System";
}

public class LoginHistoryResponse
{
    public long LoginHistoryId { get; set; }
    public bool IsSuccessful { get; set; }
    public DateTime LoginDate { get; set; }
    public string? IpAddress { get; set; }
    public string? BrowserOrDevice { get; set; }
    public string? FailureReason { get; set; }
}

public class LeaveHistorySearchRequest : IValidatableObject
{
    [DataType(DataType.Date)]
    public DateTime? FromDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime? ToDate { get; set; }

    [MaxLength(20)]
    public string? LeaveType { get; set; }

    [RegularExpression(
        @"^(Pending|Approved|Rejected|Cancelled)?$",
        ErrorMessage = "Invalid leave status.")]
    public string? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (FromDate.HasValue &&
            ToDate.HasValue &&
            FromDate.Value.Date > ToDate.Value.Date)
        {
            yield return new ValidationResult(
                "FromDate cannot be greater than ToDate.",
                new[] { nameof(FromDate), nameof(ToDate) });
        }
    }
}

public class SelfServiceLeaveHistoryItem
{
    public int LeaveId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? ManagerRemarks { get; set; }
}

public class SelfServiceLeaveHistoryResponse
{
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }

    public List<SelfServiceLeaveHistoryItem> Items { get; set; } = new();
}

public class ProfilePictureResponse
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
}