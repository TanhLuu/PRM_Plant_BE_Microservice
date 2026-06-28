using PlantCare.Shared.Domain;

namespace PlantCare.IAM.Domain.Entities;

public enum VerificationCodeType
{
    Registration = 0,
    PasswordReset = 1
}

public class VerificationCode : BaseEntity
{
    public long UserId { get; set; }
    public string Code { get; set; } = string.Empty;
    public VerificationCodeType Type { get; set; }
    public DateTime ExpiredAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int FailedAttempts { get; set; } = 0;
    public DateTime? LockedUntil { get; set; }

    public virtual User? User { get; set; }

    public bool IsLocked => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;
}
