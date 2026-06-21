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

    public ConsultationsController(IConsultationService consultationService)
    {
        _consultationService = consultationService;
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

    [HttpGet("requests")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ConsultationDto>>>> GetRequests()
    {
        var consultations = await _consultationService.GetAllConsultationsAsync();
        return Ok(ApiResponse<IEnumerable<ConsultationDto>>.SuccessResult(consultations));
    }

    [HttpPut("{id}/accept")]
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
    public async Task<ActionResult<ApiResponse<ConsultationDto>>> CompleteRequest(long id, [FromBody] ExpertConsultationResponse response)
    {
        var expertId = GetCurrentUserId();
        if (expertId == null) return Unauthorized();
        try
        {
            var consultation = await _consultationService.CompleteRequestAsync(expertId.Value, id, response);
            return Ok(ApiResponse<ConsultationDto>.SuccessResult(consultation, "Request completed"));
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
