using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClockApi.Api.Extensions;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Application.Dtos.Attendance;

namespace TimeClockApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // every action requires a valid JWT; the caller can only act on their own records
public sealed class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService) => _attendanceService = attendanceService;

    /// <summary>Clocks the authenticated employee in. 409 if already clocked in.</summary>
    [HttpPost("clock-in")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TimeEntryDto>> ClockIn(CancellationToken cancellationToken)
        => Ok(await _attendanceService.ClockInAsync(User.GetUserId(), cancellationToken));

    /// <summary>Clocks the authenticated employee out. 409 if not clocked in.</summary>
    [HttpPost("clock-out")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TimeEntryDto>> ClockOut(CancellationToken cancellationToken)
        => Ok(await _attendanceService.ClockOutAsync(User.GetUserId(), cancellationToken));

    /// <summary>Returns whether the authenticated employee is currently clocked in.</summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(CurrentStatusDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentStatusDto>> Status(CancellationToken cancellationToken)
        => Ok(await _attendanceService.GetStatusAsync(User.GetUserId(), cancellationToken));

    /// <summary>Returns the authenticated employee's attendance history (most recent first).</summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(IReadOnlyList<TimeEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TimeEntryDto>>> History(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
        => Ok(await _attendanceService.GetHistoryAsync(User.GetUserId(), from, to, cancellationToken));

    /// <summary>Worked hours per day; shifts crossing midnight are split across days.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(IReadOnlyList<DailySummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DailySummaryDto>>> Summary(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
        => Ok(await _attendanceService.GetDailySummaryAsync(User.GetUserId(), from, to, cancellationToken));
}
