using Grpc.Core;
using PlantCare.IAM.Application.Interfaces;
using PlantCare.Shared.Contracts.Protos.IAM;

namespace PlantCare.IAM.Api.gRPC;

public class IAMGrpcServiceImpl : IAMGrpcService.IAMGrpcServiceBase
{
    private readonly IUserService _userService;
    private readonly ILogger<IAMGrpcServiceImpl> _logger;

    public IAMGrpcServiceImpl(IUserService userService, ILogger<IAMGrpcServiceImpl> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    public override async Task<UserResponse> GetUserById(GetUserByIdRequest request, ServerCallContext context)
    {
        var user = await _userService.GetByIdAsync(request.UserId);
        if (user == null)
        {
            _logger.LogWarning("User not found: {UserId}", request.UserId);
            return new UserResponse();
        }

        return new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl ?? "",
            IsActive = user.IsActive,
            Role = user.Role,
            CreatedAtTicks = user.CreatedAt.Ticks
        };
    }

    public override async Task<UserResponse> GetUserByEmail(GetUserByEmailRequest request, ServerCallContext context)
    {
        var user = await _userService.GetByEmailAsync(request.Email);
        if (user == null)
        {
            _logger.LogWarning("User not found by email: {Email}", request.Email);
            return new UserResponse();
        }

        return new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl ?? "",
            IsActive = user.IsActive,
            Role = user.Role,
            CreatedAtTicks = user.CreatedAt.Ticks
        };
    }

    public override async Task<UserCountResponse> GetUserCount(GetUserCountRequest request, ServerCallContext context)
    {
        var users = await _userService.GetAllAsync();
        var userList = users.ToList();
        
        return new UserCountResponse
        {
            TotalUsers = userList.Count,
            ExpertsCount = userList.Count(u => u.Role == "Expert")
        };
    }

    public override async Task<UsersListResponse> GetUsersByRole(GetUsersByRoleRequest request, ServerCallContext context)
    {
        var role = Enum.Parse<Shared.Domain.Enums.UserRole>(request.Role, ignoreCase: true);
        var users = await _userService.GetByRoleAsync(role);

        var response = new UsersListResponse();
        foreach (var user in users)
        {
            response.Users.Add(new UserResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl ?? "",
                IsActive = user.IsActive,
                Role = user.Role,
                CreatedAtTicks = user.CreatedAt.Ticks
            });
        }

        return response;
    }
}
