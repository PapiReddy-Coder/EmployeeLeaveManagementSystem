namespace EmployeeLeaveManagementSystem.DTOs;

public class CreateHolidayRequest
{
    public string HolidayName { get; set; } = string.Empty;
    public DateTime HolidayDate { get; set; }
    public string ScopeType { get; set; } = "Global";
    public int? DepartmentId { get; set; }
    public string? Region { get; set; }
    public bool IsOptional { get; set; }
}

public class UpdateHolidayRequest : CreateHolidayRequest
{
}

public class HolidayResponse
{
    public int HolidayCalendarId { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public DateTime HolidayDate { get; set; }
    public string ScopeType { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? Region { get; set; }
    public bool IsOptional { get; set; }
    public bool IsActive { get; set; }
}
