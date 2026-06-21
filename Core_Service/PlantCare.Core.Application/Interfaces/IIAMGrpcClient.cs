using PlantCare.Shared.Contracts.Protos.IAM;

namespace PlantCare.Core.Application.Interfaces;

public interface IIAMGrpcClient
{
    Task<UserDto?> GetUserByIdAsync(long userId);
    Task<UserDto?> GetUserByEmailAsync(string email);
    Task<UserCountsDto> GetUserCountsAsync();
    Task<IEnumerable<UserDto>> GetUsersByRoleAsync(string role);
}

public class UserDto
{
    public long Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UserCountsDto
{
    public int TotalUsers { get; set; }
    public int ExpertsCount { get; set; }
}
