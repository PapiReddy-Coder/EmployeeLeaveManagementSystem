using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IHolidayCalendarService
{
    Task<HolidayResponse> AddHolidayAsync(CreateHolidayRequest request);
    Task<HolidayResponse> UpdateHolidayAsync(int id, UpdateHolidayRequest request);
    Task DeleteHolidayAsync(int id);
    Task<List<HolidayResponse>> ListHolidaysAsync(int year, int? month = null);
}
