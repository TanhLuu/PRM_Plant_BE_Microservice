using PlantCare.Shared.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;

namespace PlantCare.Core.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<NotificationDto>>>> GetMyNotifications()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var notifications = await _notificationService.GetUserNotificationsAsync(userId.Value);
        return Ok(ApiResponse<IEnumerable<NotificationDto>>.SuccessResult(notifications));
    }

    [HttpGet("unread")]
    public async Task<ActionResult<ApiResponse<IEnumerable<NotificationDto>>>> GetUnreadNotifications()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var notifications = await _notificationService.GetUnreadNotificationsAsync(userId.Value);
        return Ok(ApiResponse<IEnumerable<NotificationDto>>.SuccessResult(notifications));
    }

    [HttpGet("unread/count")]
    public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var count = await _notificationService.GetUnreadCountAsync(userId.Value);
        return Ok(ApiResponse<int>.SuccessResult(count));
    }

    [HttpPost]
    [Authorize(Roles = "Expert,Admin")]
    public async Task<ActionResult<ApiResponse<NotificationDto>>> Create([FromBody] CreateNotificationRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        request.SenderId = User.GetUserId();
        var dto = await _notificationService.CreateAsync(request);
        return Ok(ApiResponse<NotificationDto>.SuccessResult(dto, "Notification created"));
    }

    [HttpPut("{id}/read")]
    public async Task<ActionResult> MarkAsRead(long id)
    {
        await _notificationService.MarkAsReadAsync(User.GetUserId(), id);
        return Ok(ApiResponse<object>.SuccessResult(null!, "Notification marked as read"));
    }

    [HttpPut("read-all")]
    public async Task<ActionResult> MarkAllAsRead()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        await _notificationService.MarkAllAsReadAsync(userId.Value);
        return Ok(ApiResponse<object>.SuccessResult(null!, "All notifications marked as read"));
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(long id)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            await _notificationService.DeleteAsync(userId.Value, id);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Notification deleted"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResult(ex.Message));
        }
    }

    [HttpDelete]
    public async Task<ActionResult> DeleteAll()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        await _notificationService.DeleteAllAsync(userId.Value);
        return Ok(ApiResponse<object>.SuccessResult(null!, "All notifications deleted"));
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IConsultationService _consultationService;

    public AdminController(IDashboardService dashboardService, IConsultationService consultationService)
    {
        _dashboardService = dashboardService;
        _consultationService = consultationService;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<AdminDashboardDto>>> GetStats()
    {
        var stats = await _dashboardService.GetAdminDashboardAsync();
        return Ok(ApiResponse<AdminDashboardDto>.SuccessResult(stats));
    }

    [HttpGet("consultations")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ConsultationDto>>>> GetAllConsultations()
    {
        var consultations = await _consultationService.GetAllConsultationsAsync();
        return Ok(ApiResponse<IEnumerable<ConsultationDto>>.SuccessResult(consultations));
    }

    [HttpGet("consultations/pending/count")]
    public async Task<ActionResult<ApiResponse<int>>> GetPendingConsultationsCount()
    {
        var count = await _consultationService.GetPendingCountAsync();
        return Ok(ApiResponse<int>.SuccessResult(count));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("user")]
    public async Task<ActionResult<ApiResponse<DashboardStatsDto>>> GetUserDashboard()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var stats = await _dashboardService.GetUserDashboardAsync(userId.Value);
        return Ok(ApiResponse<DashboardStatsDto>.SuccessResult(stats));
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}
