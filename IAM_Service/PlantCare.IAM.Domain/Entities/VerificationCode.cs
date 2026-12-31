using PlantCare.Shared.Domain;

namespace PlantCare.IAM.Domain.Entities;

public enum VerificationCodeType
{
    Registration = 0,
    PasswordReset = 1
}

public class VerificationCode : BaseEntity
{
    public const int MaxAttempts = 5;

    public long UserId { get; set; }
    public string Code { get; set; } = string.Empty;
    public VerificationCodeType Type { get; set; }
    public DateTime ExpiredAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int FailedAttempts { get; set; } = 0;

    public virtual User? User { get; set; }
}
