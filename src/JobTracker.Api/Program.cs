using System.Text.Json.Serialization;
using JobTracker.Api.Applications;
using JobTracker.Api.Auth;
using JobTracker.Api.Data;
using JobTracker.Api.Domain;
using JobTracker.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

services.AddSingleton(TimeProvider.System);
services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        DatabaseConnection.Parse(builder.Configuration.GetConnectionString("Default")),
        // A hosted database may sleep when idle and drop its connections, so try again.
        npgsql => npgsql.EnableRetryOnFailure()));

// Identity hashes passwords and locks an account after repeated wrong attempts.
services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<AppDbContext>();

// Fail at startup, not at the first login, if the signing key is missing or too short.
services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Value.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Value.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.Value.CreateSigningKey(),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Every endpoint needs a signed-in user unless it is explicitly marked [AllowAnonymous].
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

services.AddAuthRateLimiting();
services.AddScoped<TokenService>();
services.AddScoped<DemoService>();
services.AddScoped<ApplicationService>();

// Enums travel as names ("Interview"), not numbers. The API docs read the second setting.
var enumAsText = new JsonStringEnumConverter(allowIntegerValues: false);
services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumAsText));
services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumAsText));

services.AddProblemDetails();
services.AddHealthChecks();
services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseWebApp();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
