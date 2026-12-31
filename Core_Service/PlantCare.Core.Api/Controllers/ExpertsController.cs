using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace PlantCare.Core.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpertsController : ControllerBase
{
    private readonly IExpertService _expertService;

    public ExpertsController(IExpertService expertService)
    {
        _expertService = expertService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<ExpertProfileDto>>>> GetAllExperts()
    {
        var experts = await _expertService.GetAllExpertProfilesAsync();
        return Ok(ApiResponse<IEnumerable<ExpertProfileDto>>.SuccessResult(experts));
    }

    [HttpGet("{id}/profile")]
    [Authorize(Roles = "Admin,Expert,User")]
    public async Task<ActionResult<ApiResponse<ExpertProfileDto>>> GetProfile(long id)
    {
        var profile = await _expertService.GetProfileByUserIdAsync(id);
        if (profile == null)
        {
            return NotFound(ApiResponse<ExpertProfileDto>.ErrorResult("Expert profile not found."));
        }
        return Ok(ApiResponse<ExpertProfileDto>.SuccessResult(profile));
    }

    [HttpGet("{id}/ratings")]
    [Authorize(Roles = "Admin,Expert,User")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ExpertRatingDto>>>> GetRatings(long id)
    {
        var ratings = await _expertService.GetExpertRatingsAsync(id);
        return Ok(ApiResponse<IEnumerable<ExpertRatingDto>>.SuccessResult(ratings));
    }

    [HttpGet("all-ratings")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IEnumerable<ExpertRatingDto>>>> GetAllRatings()
    {
        var ratings = await _expertService.GetAllRatingsAsync();
        return Ok(ApiResponse<IEnumerable<ExpertRatingDto>>.SuccessResult(ratings));
    }

    [HttpPut("profile")]
    [Authorize(Roles = "Expert")]
    public async Task<ActionResult<ApiResponse<ExpertProfileDto>>> UpdateProfile([FromBody] UpdateExpertProfileRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var profile = await _expertService.UpdateProfileAsync(userId.Value, request);
            return Ok(ApiResponse<ExpertProfileDto>.SuccessResult(profile, "Cập nhật hồ sơ chuyên gia thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ExpertProfileDto>.ErrorResult(ex.Message));
        }
    }

    private long? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
    }
}
