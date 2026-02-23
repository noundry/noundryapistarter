namespace NoundryAPIStarter.Api.Middleware;

public class ApiKeyMiddleware(RequestDelegate next)
{
    private static readonly string[] ExemptPrefixes = ["/health", "/scalar", "/openapi"];

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;

        if (path.Equals("/") || ExemptPrefixes.Any(p => path.StartsWithSegments(p)))
        {
            await next(context);
            return;
        }

        var expectedKey = Environment.GetEnvironmentVariable("API_KEY")
            ?? context.RequestServices.GetRequiredService<IConfiguration>().GetValue<string>("ApiKey");

        if (string.IsNullOrEmpty(expectedKey))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var providedKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "API key is required." });
            return;
        }

        if (!string.Equals(expectedKey, providedKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Invalid API key." });
            return;
        }

        await next(context);
    }
}
