namespace JobTracker.Api.Data;

/// <summary>Maximum text lengths, shared by the database columns and request validation.</summary>
public static class FieldLimits
{
    public const int Company = 200;
    public const int Position = 200;
    public const int Location = 200;
    public const int PostingUrl = 2000;
    public const int Notes = 4000;
}
