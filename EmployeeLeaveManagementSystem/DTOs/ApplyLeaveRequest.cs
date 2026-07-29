using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class ApplyLeaveRequest
{
    [Required]
    [RegularExpression("CL|SL|EL", ErrorMessage = "LeaveType must be CL, SL, or EL.")]
    public string LeaveType { get; set; } = string.Empty;

    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
