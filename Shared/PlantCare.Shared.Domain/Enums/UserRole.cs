namespace PlantCare.Shared.Domain.Enums;

public enum UserRole
{
    User = 0,
    Expert = 1,
    Admin = 2
}

public enum LightLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}

public enum CareActionType
{
    Watering = 0,
    Fertilizing = 1,
    Pruning = 2,
    Repotting = 3,
    PestControl = 4,
    Other = 5
}

public enum ConsultationStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2,
    Completed = 3,
    Cancelled = 4
}

public enum NotificationType
{
    WateringReminder = 0,
    FertilizingReminder = 1,
    ConsultationResponse = 2,
    AIAnalysisComplete = 3,
    ExpertAdvice = 4,
    System = 5
}

public enum SeverityLevel
{
    Mild = 1,
    Moderate = 2,
    Severe = 3
}
