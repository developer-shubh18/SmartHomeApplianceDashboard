namespace SmartHome.Domain.Enums;

public enum AnomalySeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum AnomalyType
{
    PowerSpike,
    Overload,
    PhantomLoad,
    AbnormalHours
}
