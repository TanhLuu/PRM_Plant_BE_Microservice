using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;

namespace PlantCare.Core.Application.Services;

public class ExpertService : IExpertService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIAMGrpcClient _iamGrpcClient;

    public ExpertService(IUnitOfWork unitOfWork, IIAMGrpcClient iamGrpcClient)
    {
        _unitOfWork = unitOfWork;
        _iamGrpcClient = iamGrpcClient;
    }

    public async Task<ExpertProfileDto?> GetProfileByUserIdAsync(long userId)
    {
        var user = await _iamGrpcClient.GetUserByIdAsync(userId);
        if (user == null || user.Role != "Expert")
        {
            return null;
        }

        var profile = await _unitOfWork.ExpertProfiles.GetByUserIdAsync(userId);
        if (profile == null)
        {
            // Auto-create profile if user is expert but doesn't have profile yet
            profile = new ExpertProfile
            {
                UserId = userId,
                Description = string.Empty,
                Specialization = string.Empty,
                AverageRating = 0.0,
                RatingCount = 0,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.ExpertProfiles.AddAsync(profile);
            await _unitOfWork.SaveChangesAsync();
        }

        return new ExpertProfileDto
        {
            UserId = profile.UserId,
            FullName = user.FullName,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl,
            Description = profile.Description,
            Specialization = profile.Specialization,
            AverageRating = profile.AverageRating,
            RatingCount = profile.RatingCount
        };
    }

    public async Task<ExpertProfileDto> UpdateProfileAsync(long userId, UpdateExpertProfileRequest request)
    {
        var user = await _iamGrpcClient.GetUserByIdAsync(userId);
        if (user == null || user.Role != "Expert")
        {
            throw new InvalidOperationException("User is not an Expert");
        }

        var profile = await _unitOfWork.ExpertProfiles.GetByUserIdAsync(userId);
        if (profile == null)
        {
            profile = new ExpertProfile
            {
                UserId = userId,
                Description = request.Description,
                Specialization = request.Specialization,
                AverageRating = 0.0,
                RatingCount = 0,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.ExpertProfiles.AddAsync(profile);
        }
        else
        {
            profile.Description = request.Description;
            profile.Specialization = request.Specialization;
            profile.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.ExpertProfiles.UpdateAsync(profile);
        }

        await _unitOfWork.SaveChangesAsync();

        return new ExpertProfileDto
        {
            UserId = profile.UserId,
            FullName = user.FullName,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl,
            Description = profile.Description,
            Specialization = profile.Specialization,
            AverageRating = profile.AverageRating,
            RatingCount = profile.RatingCount
        };
    }

    public async Task<IEnumerable<ExpertProfileDto>> GetAllExpertProfilesAsync()
    {
        var expertUsers = (await _iamGrpcClient.GetUsersByRoleAsync("Expert"))
            .Where(u => u.IsActive)
            .ToList();
        var dbProfiles = (await _unitOfWork.ExpertProfiles.GetAllAsync()).ToDictionary(p => p.UserId);

        var result = new List<ExpertProfileDto>();
        foreach (var user in expertUsers)
        {
            dbProfiles.TryGetValue(user.Id, out var profile);
            result.Add(new ExpertProfileDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl,
                Description = profile?.Description ?? string.Empty,
                Specialization = profile?.Specialization ?? string.Empty,
                AverageRating = profile?.AverageRating ?? 0.0,
                RatingCount = profile?.RatingCount ?? 0
            });
        }

        return result;
    }

    public async Task<ExpertRatingDto> RateExpertAsync(long userId, long consultationId, RateExpertRequest request)
    {
        if (request.RatingScore < 1 || request.RatingScore > 5)
        {
            throw new ArgumentException("Rating score must be between 1 and 5.");
        }

        var consultation = await _unitOfWork.Consultations.GetByIdAsync(consultationId);
        if (consultation == null)
        {
            throw new InvalidOperationException("Consultation request not found.");
        }

        if (consultation.UserId != userId)
        {
            throw new UnauthorizedAccessException("You are not authorized to rate this consultation.");
        }

        if (consultation.Status != ConsultationStatus.Completed)
        {
            throw new InvalidOperationException("You can only rate a consultation that is completed.");
        }

        if (!consultation.ExpertId.HasValue)
        {
            throw new InvalidOperationException("This consultation does not have an assigned expert.");
        }

        var expertId = consultation.ExpertId.Value;

        // Check if already rated
        var existingRating = await _unitOfWork.ExpertRatings.GetByConsultationRequestIdAsync(consultationId);
        if (existingRating != null)
        {
            throw new InvalidOperationException("This consultation has already been rated.");
        }

        var rating = new ExpertRating
        {
            ConsultationRequestId = consultationId,
            UserId = userId,
            ExpertId = expertId,
            RatingScore = request.RatingScore,
            Comment = request.Comment,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.ExpertRatings.AddAsync(rating);
        await _unitOfWork.SaveChangesAsync(); // save rating first

        // Recalculate average rating and count for the expert
        var allRatings = (await _unitOfWork.ExpertRatings.GetByExpertIdAsync(expertId)).ToList();
        var profile = await _unitOfWork.ExpertProfiles.GetByUserIdAsync(expertId);
        if (profile == null)
        {
            profile = new ExpertProfile
            {
                UserId = expertId,
                Description = string.Empty,
                Specialization = string.Empty,
                AverageRating = 0.0,
                RatingCount = 0,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.ExpertProfiles.AddAsync(profile);
        }

        profile.RatingCount = allRatings.Count;
        profile.AverageRating = Math.Round(allRatings.Average(r => r.RatingScore), 1);
        profile.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.ExpertProfiles.UpdateAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        var ratingUser = await _iamGrpcClient.GetUserByIdAsync(userId);

        return new ExpertRatingDto
        {
            Id = rating.Id,
            ConsultationRequestId = rating.ConsultationRequestId,
            UserId = rating.UserId,
            UserName = ratingUser?.FullName ?? "Unknown User",
            UserAvatarUrl = ratingUser?.AvatarUrl,
            ExpertId = rating.ExpertId,
            RatingScore = rating.RatingScore,
            Comment = rating.Comment,
            CreatedAt = rating.CreatedAt
        };
    }

    public async Task<IEnumerable<ExpertRatingDto>> GetExpertRatingsAsync(long expertId)
    {
        var ratings = await _unitOfWork.ExpertRatings.GetByExpertIdAsync(expertId);
        var result = new List<ExpertRatingDto>();

        foreach (var r in ratings)
        {
            var ratingUser = await _iamGrpcClient.GetUserByIdAsync(r.UserId);
            result.Add(new ExpertRatingDto
            {
                Id = r.Id,
                ConsultationRequestId = r.ConsultationRequestId,
                UserId = r.UserId,
                UserName = ratingUser?.FullName ?? "Unknown User",
                UserAvatarUrl = ratingUser?.AvatarUrl,
                ExpertId = r.ExpertId,
                RatingScore = r.RatingScore,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            });
        }

        return result;
    }

    public async Task<IEnumerable<ExpertRatingDto>> GetAllRatingsAsync()
    {
        var ratings = await _unitOfWork.ExpertRatings.GetAllAsync();
        var result = new List<ExpertRatingDto>();

        foreach (var r in ratings)
        {
            var ratingUser = await _iamGrpcClient.GetUserByIdAsync(r.UserId);
            var expertUser = await _iamGrpcClient.GetUserByIdAsync(r.ExpertId);
            result.Add(new ExpertRatingDto
            {
                Id = r.Id,
                ConsultationRequestId = r.ConsultationRequestId,
                UserId = r.UserId,
                UserName = ratingUser?.FullName ?? "Unknown User",
                UserAvatarUrl = ratingUser?.AvatarUrl,
                ExpertId = r.ExpertId,
                ExpertName = expertUser?.FullName ?? "Unknown Expert",
                RatingScore = r.RatingScore,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            });
        }

        return result;
    }
}
