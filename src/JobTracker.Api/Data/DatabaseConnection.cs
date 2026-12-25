using Npgsql;

namespace JobTracker.Api.Data;

public static class DatabaseConnection
{
    /// <summary>
    /// Accepts both forms that hosts hand out: "Host=...;Database=..." and "postgresql://user:password@host/database".
    /// Errors never contain the value itself, because it holds the password and errors end up in logs.
    /// </summary>
    public static string Parse(string? value)
    {
        value = RemoveOuterQuotes(value?.Trim().TrimEnd(';') ?? "");
        if (value.Length == 0)
        {
            throw new InvalidOperationException("The setting ConnectionStrings:Default is empty. It must hold the database address.");
        }

        try
        {
            return value.StartsWith("postgres://") || value.StartsWith("postgresql://")
                ? FromUrl(new Uri(value))
                : new NpgsqlConnectionStringBuilder(value).ConnectionString;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or KeyNotFoundException)
        {
            throw new InvalidOperationException(
                "The setting ConnectionStrings:Default is not a valid database address. " +
                "It must start with \"Host=\" or \"postgresql://\".");
        }
    }

    /// <summary>Quotes are easily copied along from a code sample. Quotes inside the value are left alone.</summary>
    private static string RemoveOuterQuotes(string value) =>
        value.Length > 1 && value[0] is ('"' or '\'') && value[^1] == value[0] ? value[1..^1].Trim() : value;

    private static string FromUrl(Uri url)
    {
        var credentials = url.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.IsDefaultPort || url.Port < 0 ? NpgsqlConnection.DefaultPort : url.Port,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null
        };

        foreach (var option in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = option.Split('=', 2);
            var setting = parts.Length > 1 ? parts[1].Replace("-", "") : "";
            switch (parts[0])
            {
                case "sslmode":
                    builder.SslMode = Enum.Parse<SslMode>(setting, ignoreCase: true);
                    break;
                case "channel_binding":
                    builder.ChannelBinding = Enum.Parse<ChannelBinding>(setting, ignoreCase: true);
                    break;
            }
        }

        return builder.ConnectionString;
    }
}
