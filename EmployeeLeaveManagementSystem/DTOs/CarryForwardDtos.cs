namespace EmployeeLeaveManagementSystem.DTOs;

public class CarryForwardProcessRequest
{
    public int FromYear { get; set; }
    public int ToYear { get; set; }
}

public class CarryForwardResultResponse
{
    public int ProcessedUsers { get; set; }
    public int ProcessedEntries { get; set; }
    public decimal TotalCarriedForwardDays { get; set; }
    public string Message { get; set; } = string.Empty;
}
