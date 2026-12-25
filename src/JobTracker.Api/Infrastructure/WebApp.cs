namespace JobTracker.Api.Infrastructure;

public static class WebApp
{
    /// <summary>
    /// Serves the React app from wwwroot, where "npm run build" and the Docker build put it.
    /// </summary>
    public static void UseWebApp(this WebApplication app)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                var headers = context.Context.Response.Headers;

                // Run only our own scripts, and never inside another site's frame.
                headers.ContentSecurityPolicy =
                    "default-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
                headers.XContentTypeOptions = "nosniff";

                // Vite puts a hash in the name of every file in /assets, so those never change.
                headers.CacheControl = context.Context.Request.Path.StartsWithSegments("/assets")
                    ? "public, max-age=31536000, immutable"
                    : "no-cache";
            }
        });
    }
}
