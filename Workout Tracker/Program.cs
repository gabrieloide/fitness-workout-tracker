using Microsoft.EntityFrameworkCore;
using Workout_Tracker;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Workout_Tracker.Services;
using Workout_Tracker.Endpoints;
using Workout_Tracker.Options;
using Workout_Tracker.Infrastructure;
using Asp.Versioning;
using Scalar.AspNetCore;
using Npgsql;
using Microsoft.AspNetCore.Authorization;
using Workout_Tracker.Authorization;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

var key = builder.Configuration["Jwt:Key"];
var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];

var keyHandler = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));

builder.Services.AddAuthorization(options => 
{
    options.AddPolicy("WorkoutOwner", policy =>
    {
        policy.Requirements.Add(new WorkoutOwnerRequirement());
    });
});
builder.Services.AddMemoryCache();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = keyHandler
    };
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("StrictFrontend", policy =>
    policy.WithOrigins("http://localhost:5173", "https://workouttracker.app")
          .WithMethods("GET", "POST", "PUT", "DELETE")
          .WithHeaders("Authorization", "Content-Type", "Idempotency-Key")
    );
});

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
})
.AddOpenApi();

builder.Services.AddDbContext<WorkoutTrackerDb>(options =>
    options.UseNpgsql(connectionString)
    .LogTo(Console.WriteLine,
    new[] { DbLoggerCategory.Database.Command.Name },
    LogLevel.Information));

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>();

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString!));
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
});

builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new Microsoft.Extensions.Caching.Hybrid.HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromSeconds(30)
    };

});

builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<IAuthorizationHandler, WorkoutOwnerHandler>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseCors("StrictFrontend");

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    }
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapWorkoutEndpoints();
app.MapExerciseEndpoints();

app.MapOpenApi().WithDocumentPerVersion();
app.MapScalarApiReference();

app.Run();
