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
public class PlantsController : ControllerBase
{
    private readonly IPlantService _plantService;

    public PlantsController(IPlantService plantService)
    {
        _plantService = plantService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<PlantDto>>>> GetMyPlants()
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var plants = await _plantService.GetByUserIdAsync(userId.Value);
        return Ok(ApiResponse<IEnumerable<PlantDto>>.SuccessResult(plants));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<PlantDto>>> GetPlant(long id)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        var plant = await _plantService.GetByIdAsync(id);
        if (plant == null) return NotFound(ApiResponse<PlantDto>.ErrorResult("Plant not found"));
        return Ok(ApiResponse<PlantDto>.SuccessResult(plant));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<PlantDto>>> CreatePlant([FromBody] CreatePlantRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            var plant = await _plantService.CreateAsync(userId.Value, request);
            return CreatedAtAction(nameof(GetPlant), new { id = plant.Id }, ApiResponse<PlantDto>.SuccessResult(plant, "Plant created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<PlantDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<PlantDto>>> UpdatePlant(long id, [FromBody] UpdatePlantRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            var plant = await _plantService.UpdateAsync(userId.Value, id, request);
            return Ok(ApiResponse<PlantDto>.SuccessResult(plant, "Plant updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<PlantDto>.ErrorResult(ex.Message));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeletePlant(long id)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();
        try
        {
            await _plantService.DeleteAsync(userId.Value, id);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Plant deleted successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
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
[Authorize]
public class SpeciesController : ControllerBase
{
    private readonly IPlantSpeciesService _speciesService;

    public SpeciesController(IPlantSpeciesService speciesService)
    {
        _speciesService = speciesService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IEnumerable<PlantSpeciesDto>>>> GetAll()
    {
        var species = await _speciesService.GetAllAsync();
        return Ok(ApiResponse<IEnumerable<PlantSpeciesDto>>.SuccessResult(species));
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PlantSpeciesDto>>> GetById(long id)
    {
        var species = await _speciesService.GetByIdAsync(id);
        if (species == null) return NotFound(ApiResponse<PlantSpeciesDto>.ErrorResult("Plant species not found"));
        return Ok(ApiResponse<PlantSpeciesDto>.SuccessResult(species));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<PlantSpeciesDto>>> Create([FromBody] CreatePlantSpeciesRequest request)
    {
        try
        {
            var species = await _speciesService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = species.Id }, ApiResponse<PlantSpeciesDto>.SuccessResult(species, "Plant species created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<PlantSpeciesDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<PlantSpeciesDto>>> Update(long id, [FromBody] UpdatePlantSpeciesRequest request)
    {
        try
        {
            var species = await _speciesService.UpdateAsync(id, request);
            return Ok(ApiResponse<PlantSpeciesDto>.SuccessResult(species, "Plant species updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<PlantSpeciesDto>.ErrorResult(ex.Message));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(long id)
    {
        var species = await _speciesService.GetByIdAsync(id);
        if (species == null)
            return NotFound(ApiResponse<object>.ErrorResult("Plant species not found"));

        try
        {
            await _speciesService.DeleteAsync(id);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Plant species deleted successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
    }
}
