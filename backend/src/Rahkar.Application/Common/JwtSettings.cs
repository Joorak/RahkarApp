namespace Rahkar.Application.Common;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = "Rahkar_SuperSecret_Key_AtLeast32Chars!";
    public string Issuer { get; set; } = "Rahkar";
    public string Audience { get; set; } = "Rahkar.Clients";
    public int ExpirationMinutes { get; set; } = 480;       // 8 hours
    public int RememberMeDays { get; set; } = 30;
}
