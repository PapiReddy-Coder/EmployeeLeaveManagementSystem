using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class HolidayCalendar
{
    public int HolidayCalendarId { get; set; }

    [Required]
    [MaxLength(150)]
    public string HolidayName { get; set; } = string.Empty;

    public DateTime HolidayDate { get; set; }

    [Required]
    [MaxLength(30)]
    public string ScopeType { get; set; } = "Global"; // Global / Department / Region

    public int? DepartmentId { get; set; }

    [MaxLength(100)]
    public string? Region { get; set; }

    public bool IsOptional { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department? Department { get; set; }
}
