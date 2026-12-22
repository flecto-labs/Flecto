namespace Flecto.Dapper.IntegrationTests.Fixtures;

/// <summary>
/// Marks a test that describes the correct behavior but fails because of a known bug.
/// Skipped by default; set FLECTO_RUN_KNOWN_BUGS=1 to run it.
/// Replace with <see cref="FactAttribute"/> once the bug is fixed.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class KnownBugFactAttribute : FactAttribute
{
    public KnownBugFactAttribute(string reason)
    {
        if (Environment.GetEnvironmentVariable("FLECTO_RUN_KNOWN_BUGS") != "1")
            Skip = $"Known bug: {reason}";
    }
}
