namespace BliniGroup.Api.Infrastructure;

public static class ProductionConfiguration
{
    public static void Validate(WebApplicationBuilder builder)
    {
        var required = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = builder.Configuration.GetConnectionString("DefaultConnection"),
            ["Jwt:AccessSecret"] = builder.Configuration["Jwt:AccessSecret"],
            ["Jwt:RefreshSecret"] = builder.Configuration["Jwt:RefreshSecret"],
            ["Company:BusinessNumber"] = builder.Configuration["Company:BusinessNumber"],
            ["Company:FiscalNumber"] = builder.Configuration["Company:FiscalNumber"],
            ["Company:VatNumber"] = builder.Configuration["Company:VatNumber"],
            ["Company:Address"] = builder.Configuration["Company:Address"]
        };
        var missing = required.Where(x => string.IsNullOrWhiteSpace(x.Value)).Select(x => x.Key).ToArray();
        if (missing.Length > 0) throw new InvalidOperationException($"Konfigurimi production mungon: {string.Join(", ", missing)}");
        if (!builder.Environment.IsDevelopment() && (builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? []).Length == 0)
            throw new InvalidOperationException("AllowedOrigins duhet të përmbajë domain-in HTTPS të frontend-it.");
        foreach (var key in new[] { "Jwt:AccessSecret", "Jwt:RefreshSecret" })
        {
            var value = builder.Configuration[key]!;
            if (value.Length < 48 || value.Contains("DEVELOPMENT", StringComparison.OrdinalIgnoreCase) || value.Contains("change-me", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"{key} duhet të jetë sekret unik me së paku 48 karaktere.");
        }
        var adminPassword = builder.Configuration["Seed:AdminPassword"];
        if (!string.IsNullOrEmpty(adminPassword) && adminPassword.Length < 14)
            throw new InvalidOperationException("Seed:AdminPassword duhet të ketë së paku 14 karaktere.");
    }
}
