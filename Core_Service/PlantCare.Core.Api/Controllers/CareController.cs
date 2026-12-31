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
public class CareController : ControllerBase
{
    private readonly ICareService _careService;

    public CareController(ICareService careService)
    {
        _careService = careService;
    }

    [HttpGet("{plantId}/logs")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CareLogDto>>>> GetCareLogs(long plantId)
    {
        var logs = await _careService.GetPlantCareLogsAsync(User.GetUserId(), plantId);
        return Ok(ApiResponse<IEnumerable<CareLogDto>>.SuccessResult(logs));
    }

    [HttpPost("{plantId}/log")]
    public async Task<ActionResult<ApiResponse<CareLogDto>>> LogCareAction(long plantId, [FromBody] CreateCareLogRequest request)
    {
        try
        {
            var log = await _careService.LogCareActionAsync(User.GetUserId(), plantId, request);
            return Ok(ApiResponse<CareLogDto>.SuccessResult(log, "Care action logged successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<CareLogDto>.ErrorResult(ex.Message));
        }
    }

    [HttpGet("{plantId}/symptoms")]
    public async Task<ActionResult<ApiResponse<IEnumerable<PlantSymptomDto>>>> GetSymptoms(long plantId)
    {
        var symptoms = await _careService.GetPlantSymptomsAsync(User.GetUserId(), plantId);
        return Ok(ApiResponse<IEnumerable<PlantSymptomDto>>.SuccessResult(symptoms));
    }

    [HttpPost("{plantId}/symptoms")]
    public async Task<ActionResult> RecordSymptom(long plantId, [FromBody] RecordSymptomRequest request)
    {
        try
        {
            await _careService.RecordSymptomAsync(User.GetUserId(), plantId, request);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Symptom recorded successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
    }

    [HttpGet("symptoms")]
    public async Task<ActionResult<ApiResponse<IEnumerable<SymptomDto>>>> GetAllSymptoms()
    {
        var symptoms = await _careService.GetAllSymptomsAsync();
        return Ok(ApiResponse<IEnumerable<SymptomDto>>.SuccessResult(symptoms));
    }

    [HttpPut("{plantId}/symptoms/{symptomRecordId}")]
    public async Task<ActionResult<ApiResponse<PlantSymptomDto>>> UpdatePlantSymptom(long plantId, long symptomRecordId, [FromBody] RecordSymptomRequest request)
    {
        try
        {
            var updated = await _careService.UpdatePlantSymptomAsync(User.GetUserId(), plantId, symptomRecordId, request);
            return Ok(ApiResponse<PlantSymptomDto>.SuccessResult(updated, "Plant symptom updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<PlantSymptomDto>.ErrorResult(ex.Message));
        }
    }

    [HttpDelete("{plantId}/symptoms/{symptomRecordId}")]
    public async Task<ActionResult> DeletePlantSymptom(long plantId, long symptomRecordId)
    {
        try
        {
            await _careService.DeletePlantSymptomAsync(User.GetUserId(), plantId, symptomRecordId);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Plant symptom deleted successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
    }
}
