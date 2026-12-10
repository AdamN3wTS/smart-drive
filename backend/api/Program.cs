using System.Text;
using System.Threading.RateLimiting;
using api.Data;
using api.Helpers;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Microsoft.OpenApi;

using Microsoft.EntityFrameworkCore;
using api.IDbServices;
using api.DbServices;
using api.IDbService;
using api.DbService;
using api.IServices;
using api.Services;
using Cloudflare.NET.Core;
using Cloudflare.NET.R2;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCloudflareApiClient(builder.Configuration);
builder.Services.AddCloudflareR2Client(builder.Configuration);
var connectionString = SafeEnvironment.GetSafeEnvironment(
    builder.Environment.IsDevelopment() ? "CONNECTION_STRINGTEST" : "CONNECTION_STRING");
builder.Services.AddDbContext<AppDbContext>(o=>o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAuthentication().AddJwtBearer(o =>
{
    var key = SafeEnvironment.GetSafeEnvironment("JWT_KEY");
    var audience = SafeEnvironment.GetSafeEnvironment("JWT_AUDIENCE");
    var issuer = SafeEnvironment.GetSafeEnvironment("JWT_ISSUER");


    o.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey= new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidAudience=audience,
        ValidIssuer=issuer,
        ValidateLifetime = true,
        ValidateIssuerSigningKey=true,
        ValidateIssuer=true,
        ValidateAudience=true,
        ClockSkew=TimeSpan.Zero

    };
});
builder.Services.AddAuthorization();
builder.Services.AddScoped<IAuthService,AuthService>();
builder.Services.AddScoped<IUserDbService,UserDbService>();
builder.Services.AddScoped<IRefreshTokenDbService,RefreshTokenDbService>();
builder.Services.AddScoped<IMediaUploadService,MediaUploadService>();
builder.Services.AddScoped<IFileDbService,FileDbService>();
builder.Services.AddScoped<IFileService,FileService>();

builder.Services.AddHttpClient<IAiService,AiService>(c => c.Timeout = TimeSpan.FromMinutes(5));
builder.Services.AddSingleton<AiQueue>();
builder.Services.AddHostedService<AiWorker>();
builder.Services.AddScoped<TrialService>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("trial", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
    o.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("search", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",          
        BearerFormat = "JWT"
        
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });
});


var app = builder.Build();
AuthCookie.Secure = !app.Environment.IsDevelopment();

if (Environment.GetEnvironmentVariable("TRUST_PROXY") == "true")
{
    var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
    forwarded.KnownIPNetworks.Clear();
    forwarded.KnownProxies.Clear();
    app.UseForwardedHeaders(forwarded);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:3000")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

app.UseRouting();
app.UseCors(builder => builder
    .WithOrigins(corsOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials());
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
public partial class Program { }
