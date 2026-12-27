using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

internal static class OperatorAccess
{
    const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    const string Operator = "operator";
    internal record Login(string Password);
    internal static void AddOperatorAccess(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(Scheme).AddCookie(options =>
        {
            options.Cookie.Name = "Stockroom.Session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = 403;
                return Task.CompletedTask;
            };
        });
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddFixedWindowLimiter("sign-in", limiter =>
            {
                limiter.PermitLimit = 8;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });
    }

    internal static void UseOperatorAccess(this WebApplication app)
    {
        var password = app.Configuration["INVENTORY_PASSWORD"];
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 16 or > 128)
            throw new InvalidOperationException("Set INVENTORY_PASSWORD to a private 16–128 character value.");
        var hasher = new PasswordHasher<string>();
        var hash = hasher.HashPassword(Operator, password);
        app.Use(async (ctx, next) =>
        {
            if (!ctx.Request.IsHttps && (ctx.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip)))
            {
                ctx.Response.StatusCode = 403;
                return;
            }

            ctx.Response.Headers.CacheControl = "no-store";
            ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && ctx.Request.Headers["X-Stockroom"] != "1")
            {
                ctx.Response.StatusCode = 403;
                return;
            }

            await next(ctx);
        });
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapPost("/session", async (Login input, HttpContext context) =>
        {
            if (input.Password is not { Length: >= 16 and <= 128 } || hasher.VerifyHashedPassword(Operator, hash, input.Password) == PasswordVerificationResult.Failed)
                return Results.Unauthorized();
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, Operator) }, Scheme);
            await context.SignInAsync(Scheme, new ClaimsPrincipal(identity));
            return Results.NoContent();
        }).RequireRateLimiting("sign-in");
        app.MapDelete("/session", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync(Scheme);
            return Results.NoContent();
        }).RequireAuthorization();
    }
}
