namespace SmartHome.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = "SmartHomeSuperSecretKey_ForEnterpriseIoTPlatform_2026_Minimum32CharsLong!";
    public string Issuer { get; set; } = "SmartHome.Api";
    public string Audience { get; set; } = "SmartHome.Clients";
    public int ExpiryMinutes { get; set; } = 480; // 8 hours
}
