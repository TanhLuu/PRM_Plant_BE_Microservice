using Microsoft.Extensions.Logging;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Shared.Contracts.Protos.IAM;

namespace PlantCare.Core.Application.Services;

public class IAMGrpcClient : IIAMGrpcClient
{
    private readonly IAMGrpcService.IAMGrpcServiceClient _client;
    private readonly ILogger<IAMGrpcClient> _logger;

    public IAMGrpcClient(IAMGrpcService.IAMGrpcServiceClient client, ILogger<IAMGrpcClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<UserDto?> GetUserByIdAsync(long userId)
    {
        try
        {
            var response = await _client.GetUserByIdAsync(new GetUserByIdRequest { UserId = userId });
            
            if (response.Id == 0) return null;

            return new UserDto
            {
                Id = response.Id,
                FullName = response.FullName,
                Email = response.Email,
                AvatarUrl = string.IsNullOrEmpty(response.AvatarUrl) ? null : response.AvatarUrl,
                IsActive = response.IsActive,
                Role = response.Role,
                CreatedAt = new DateTime(response.CreatedAtTicks, DateTimeKind.Utc)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetUserById for user {UserId}", userId);
            return null;
        }
    }

    public async Task<UserDto?> GetUserByEmailAsync(string email)
    {
        try
        {
            var response = await _client.GetUserByEmailAsync(new GetUserByEmailRequest { Email = email });
            
            if (response.Id == 0) return null;

            return new UserDto
            {
                Id = response.Id,
                FullName = response.FullName,
                Email = response.Email,
                AvatarUrl = string.IsNullOrEmpty(response.AvatarUrl) ? null : response.AvatarUrl,
                IsActive = response.IsActive,
                Role = response.Role,
                CreatedAt = new DateTime(response.CreatedAtTicks, DateTimeKind.Utc)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetUserByEmail for email {Email}", email);
            return null;
        }
    }

    public async Task<UserCountsDto> GetUserCountsAsync()
    {
        try
        {
            var response = await _client.GetUserCountAsync(new GetUserCountRequest());
            
            return new UserCountsDto
            {
                TotalUsers = response.TotalUsers,
                ExpertsCount = response.ExpertsCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetUserCount");
            return new UserCountsDto { TotalUsers = 0, ExpertsCount = 0 };
        }
    }

    public async Task<IEnumerable<UserDto>> GetUsersByRoleAsync(string role)
    {
        try
        {
            var response = await _client.GetUsersByRoleAsync(new GetUsersByRoleRequest { Role = role });
            
            return response.Users.Select(u => new UserDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                AvatarUrl = string.IsNullOrEmpty(u.AvatarUrl) ? null : u.AvatarUrl,
                IsActive = u.IsActive,
                Role = u.Role,
                CreatedAt = new DateTime(u.CreatedAtTicks, DateTimeKind.Utc)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GetUsersByRole for role {Role}", role);
            return Enumerable.Empty<UserDto>();
        }
    }
}
