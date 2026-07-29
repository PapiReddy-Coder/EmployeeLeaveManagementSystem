using Asp.Versioning;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/holidays")]
[Authorize(Roles = "Admin")]
public class HolidaysController : ControllerBase
{
    private readonly IHolidayCalendarService _holidayService;

    public HolidaysController(IHolidayCalendarService holidayService)
    {
        _holidayService = holidayService;
    }

    [HttpPost]
    public async Task<IActionResult> AddHoliday(CreateHolidayRequest request)
    {
        var result = await _holidayService.AddHolidayAsync(request);
        return Ok(ApiResponse<HolidayResponse>.Ok(result, "Holiday added successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateHoliday(int id, UpdateHolidayRequest request)
    {
        var result = await _holidayService.UpdateHolidayAsync(id, request);
        return Ok(ApiResponse<HolidayResponse>.Ok(result, "Holiday updated successfully."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteHoliday(int id)
    {
        await _holidayService.DeleteHolidayAsync(id);
        return Ok(ApiResponse<object>.Ok(null, "Holiday deleted successfully."));
    }

    [HttpGet]
    [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> List([FromQuery] int year, [FromQuery] int? month = null, [FromQuery] string? search = null, [FromQuery] string sortDirection = "asc", [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _holidayService.ListHolidaysAsync(year, month);
        if (!string.IsNullOrWhiteSpace(search)) result = result.Where(x => x.HolidayName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        result = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase) ? result.OrderByDescending(x => x.HolidayDate).ToList() : result.OrderBy(x => x.HolidayDate).ToList();
        var requestedVersion = HttpContext.GetRequestedApiVersion()?.MajorVersion ?? 1;
        if (requestedVersion >= 2) return Ok(ApiResponse<PagedResponse<HolidayResponse>>.Ok(PagedResponse<HolidayResponse>.Create(result, pageNumber, pageSize), "Holidays retrieved successfully."));
        return Ok(ApiResponse<List<HolidayResponse>>.Ok(result, "Holidays retrieved successfully."));
    }
}
