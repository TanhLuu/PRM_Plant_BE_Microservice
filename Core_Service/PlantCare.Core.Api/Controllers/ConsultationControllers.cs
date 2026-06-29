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
public class ConsultationsController : ControllerBase
{
    private readonly IConsultationService _consultationService;
    private readonly IExpertService _expertService;
    private readonly IChatService _chatService;

    public ConsultationsController(IConsultationService consultationService, IExpertService expertService, IChatService chatService)
    {
        _consultationService = consultationService;
        _expertService = expertService;
        _chatService = chatService;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> CreateRequest([FromBody] CreateConsultationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            var consultation = await _consultationService.CreateRequestAsync(userId.Value, request);
            return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation, "Consultation request created"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ConsultationDto>.ErrorResult(ex.Message));
        }
    }

    [HttpGet("active-or-create/{expertId}")]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> GetOrCreateActiveRequest(long expertId)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var consultationId = await _chatService.GetOrCreateConsultationForChatAsync(userId.Value, expertId);
            var consultation = await _consultationService.GetByIdAsync(consultationId);
            if (consultation == null)
            {
                return NotFound(ApiResponse<ConsultationDto>.ErrorResult("Failed to resolve consultation."));
            }
            return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<ConsultationDto>.ErrorResult(ex.Message));
        }
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<ConsultationDto>>>> GetMyRequests()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var consultations = await _consultationService.GetUserRequestsAsync(userId.Value);
        return Ok(ApiResponse<IEnumerable<ConsultationDto>>.SuccessResult(consultations));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> GetRequest(long id)
    {
        var consultation = await _consultationService.GetByIdAsync(id);
        if (consultation == null) return NotFound(ApiResponse<ConsultationDto>.ErrorResult("Consultation not found"));
        return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation));
    }

    [HttpPost("{id}/rate")]
    public async Task<ActionResult<ApiResponse<ExpertRatingDto>>> RateExpert(long id, [FromBody] RateExpertRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            var rating = await _expertService.RateExpertAsync(userId.Value, id, request);
            return Ok(ApiResponse<ExpertRatingDto>.SuccessResult(rating, "Đánh giá chuyên gia thành công"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<ExpertRatingDto>.ErrorResult(ex.Message));
        }
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Expert,Admin")]
public class ExpertController : ControllerBase
{
    private readonly IConsultationService _consultationService;

    public ExpertController(IConsultationService consultationService)
    {
        _consultationService = consultationService;
    }

    // Admin: xem tất cả đơn tư vấn
    [HttpGet("requests")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ConsultationDto>>>> GetAllRequests()
    {
        var consultations = await _consultationService.GetAllConsultationsAsync();
        return Ok(ApiResponse<IEnumerable<ConsultationDto>>.SuccessResult(consultations));
    }

    // Expert: chỉ xem đơn của mình và đơn Pending
    [HttpGet("my-requests")]
    [Authorize(Roles = "Expert")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ConsultationDto>>>> GetMyRequests()
    {
        var expertId = GetCurrentUserId();
        if (expertId == null) return Unauthorized();
        var consultations = await _consultationService.GetExpertRequestsAsync(expertId.Value);
        return Ok(ApiResponse<IEnumerable<ConsultationDto>>.SuccessResult(consultations));
    }

    [HttpPut("{id}/accept")]
    [Authorize(Roles = "Expert")]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> AcceptRequest(long id)
    {
        var expertId = GetCurrentUserId();
        if (expertId == null) return Unauthorized();
        try
        {
            var consultation = await _consultationService.AcceptRequestAsync(expertId.Value, id);
            return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation, "Request accepted"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ConsultationDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id}/complete")]
    [Authorize(Roles = "Expert")]
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> CompleteRequest(long id, [FromBody] ExpertConsultationResponse response)
    {
        var expertId = GetCurrentUserId();
        if (expertId == null) return Unauthorized();

        // Chuyên gia chỉ được phép chọn Completed hoặc Rejected
        var allowedStatuses = new[] { "Completed", "Rejected" };
        if (string.IsNullOrWhiteSpace(response.Status) || !allowedStatuses.Contains(response.Status, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(ApiResponse<ConsultationDto>.ErrorResult(
                "Trạng thái không hợp lệ. Chỉ được phép: Completed hoặc Rejected."));
        }

        try
        {
            var consultation = await _consultationService.CompleteRequestAsync(expertId.Value, id, response);
            return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation, "Request completed"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, ApiResponse<ConsultationDto>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<ConsultationDto>.ErrorResult(ex.Message));
        }
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}
