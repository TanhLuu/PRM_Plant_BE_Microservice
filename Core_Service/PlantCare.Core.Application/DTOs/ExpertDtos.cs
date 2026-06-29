using System;

namespace PlantCare.Core.Application.DTOs;

public class ExpertProfileDto
{
    public long UserId { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Description { get; set; }
    public string? Specialization { get; set; }
    public double AverageRating { get; set; }
    public int RatingCount { get; set; }
}

public class ExpertRatingDto
{
    public long Id { get; set; }
    public long ConsultationRequestId { get; set; }
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserAvatarUrl { get; set; }
    public long ExpertId { get; set; }
    public string? ExpertName { get; set; }
    public int RatingScore { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpdateExpertProfileRequest
{
    public string? Description { get; set; }
    public string? Specialization { get; set; }
}

public class RateExpertRequest
{
    public int RatingScore { get; set; }
    public string? Comment { get; set; }
}
