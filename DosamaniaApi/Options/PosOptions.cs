namespace DosamaniaApi.Options;

/// <summary>
/// Configuration options controlling POS table lifecycle, cleanup, and user roles.
/// </summary>
public sealed class PosOptions
{
    public const string SectionName = "Pos";

    public int StaleTableTimeoutHours { get; set; } = 10;
    public int TableCleanupCheckIntervalMinutes { get; set; } = 1;
    public int SeededTableCount { get; set; } = 14;
    public string[] ValidRoles { get; set; } = ["SuperAdmin", "Admin", "Cashier", "Captain"];
}
