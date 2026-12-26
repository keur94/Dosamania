namespace DosamaniaApi.Options;

/// <summary>
/// Configuration options for JWT token generation and validation.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "DosamaniaApi";
    public string Audience { get; set; } = "DosamaniaApp";
    public int DurationInDays { get; set; } = 1;
}
