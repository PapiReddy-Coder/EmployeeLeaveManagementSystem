using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class CancelLeaveRequest
{
    [MaxLength(500)]
    public string? Remarks { get; set; }
}
