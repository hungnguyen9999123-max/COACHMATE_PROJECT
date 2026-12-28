using System.Text.Json;

internal static class LocalEnvironmentConfiguration
{
    // Local development file only. No expansion or script execution is supported.
    // JSON-quoted values preserve semicolons, quotes, backslashes and Unicode.
    public static void AddLocalEnvironmentFile(this WebApplicationBuilder builder, string[] args)
    {
        if (!builder.Environment.IsDevelopment())
            return;

        var path = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".env"));
        if (!File.Exists(path))
            return;

        var settings = new Dictionary<string, string?>();
        foreach (var line in File.ReadLines(path))
        {
            var entry = line.Trim();
            if (entry.Length == 0 || entry.StartsWith('#'))
                continue;
            var separator = entry.IndexOf('=');
            if (separator < 1)
                throw new InvalidOperationException("Invalid entry in backend .env file.");
            var key = entry[..separator].Trim();
            var value = entry[(separator + 1)..].Trim();
            if (key != "ConnectionStrings__CoachMateDb")
                throw new InvalidOperationException("Unsupported key in backend .env file.");
            try
            {
                settings["ConnectionStrings:CoachMateDb"] = value.StartsWith('"')
                    ? JsonSerializer.Deserialize<string>(value)
                    : value;
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Invalid quoted value in backend .env file.");
            }
        }

        builder.Configuration.AddInMemoryCollection(settings);
        // Explicit process variables and CLI options remain higher priority.
        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(args);
    }
}
