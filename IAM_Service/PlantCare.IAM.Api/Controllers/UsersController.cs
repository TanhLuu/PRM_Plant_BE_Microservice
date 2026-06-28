using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantCare.IAM.Application.DTOs.Auth;
using PlantCare.IAM.Application.DTOs.User;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.Shared.Common;
using System.Security.Claims;

namespace PlantCare.IAM.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAuthService _authService;

    public UsersController(IUserService userService, IAuthService authService)
    {
        _userService = userService;
        _authService = authService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetCurrentUser()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        var user = await _userService.GetByIdAsync(userId.Value);
        if (user == null)
            return NotFound(ApiResponse<UserDto>.ErrorResult("User not found"));

        return Ok(ApiResponse<UserDto>.SuccessResult(user));
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IEnumerable<UserDto>>>> GetAllUsers()
    {
        var users = await _userService.GetAllAsync();
        return Ok(ApiResponse<IEnumerable<UserDto>>.SuccessResult(users));
    }

    [HttpPost("create-expert")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<CreateExpertResponse>>> CreateExpert([FromBody] CreateExpertRequest request)
    {
        try
        {
            var result = await _authService.CreateExpertAsync(request);
            return Ok(ApiResponse<CreateExpertResponse>.SuccessResult(result, "Expert account created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<CreateExpertResponse>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id}/deactivate")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<UserDto>>> DeactivateUser(long id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId == id)
        {
            return BadRequest(ApiResponse<UserDto>.ErrorResult("Không thể tự vô hiệu hóa tài khoản của mình"));
        }

        try
        {
            await _userService.DeleteUserAsync(id);
            var user = await _userService.GetByIdAsync(id);
            return Ok(ApiResponse<UserDto>.SuccessResult(user!, "Tài khoản đã bị vô hiệu hóa"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("{id}/activate")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<UserDto>>> ActivateUser(long id)
    {
        try
        {
            var user = await _userService.ActivateUserAsync(id);
            return Ok(ApiResponse<UserDto>.SuccessResult(user, "Tài khoản đã được kích hoạt"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPut("profile")]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            var user = await _userService.UpdateProfileAsync(userId.Value, request);
            return Ok(ApiResponse<UserDto>.SuccessResult(user, "Profile updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserDto>.ErrorResult(ex.Message));
        }
    }

    [HttpPost("change-password")]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        try
        {
            await _authService.ChangePasswordAsync(userId.Value, request);
            return Ok(ApiResponse<object>.SuccessResult(null!, "Password changed successfully"));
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
