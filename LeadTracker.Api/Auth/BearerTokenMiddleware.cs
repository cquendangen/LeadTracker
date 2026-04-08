using LeadTracker.Api.Config;

namespace LeadTracker.Api.Auth;

public class BearerTokenMiddleware(RequestDelegate next, AppConfig config)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.ToString();

        if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            || authHeader["Bearer ".Length..].Trim() != config.ApiToken)
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized" });
            return;
        }

        await next(context);
    }
}
