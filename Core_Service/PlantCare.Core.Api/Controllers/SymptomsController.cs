using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Common;

namespace PlantCare.Core.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class SymptomsController : ControllerBase
{
    private readonly ICareService _careService;

    public SymptomsController(ICareService careService)
    {
        _careService = careService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<SymptomDto>>>> GetAll()
    {
        var symptoms = await _careService.GetAllSymptomsAsync();
        return Ok(ApiResponse<IEnumerable<SymptomDto>>.SuccessResult(symptoms));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<SymptomDto>>> Create([FromBody] CreateSymptomRequest request)
    {
        try
        {
            var symptom = await _careService.CreateSymptomAsync(request);
            return Ok(ApiResponse<SymptomDto>.SuccessResult(symptom, "Symptom created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<SymptomDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<SymptomDto>>> Update(int id, [FromBody] UpdateSymptomRequest request)
    {
        try
        {
            var symptom = await _careService.UpdateSymptomAsync(id, request);
            return Ok(ApiResponse<SymptomDto>.SuccessResult(symptom, "Symptom updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<SymptomDto>.ErrorResult(ex.Message));
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id)
    {
        var symptom = await _careService.GetSymptomByIdAsync(id);
        if (symptom == null)
            return NotFound(ApiResponse<object>.ErrorResult("Symptom not found"));

        try
        {
            await _careService.DeleteSymptomAsync(id);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Symptom deleted successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
    }
}
