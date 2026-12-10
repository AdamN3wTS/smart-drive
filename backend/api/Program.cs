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
using Microsoft.AspNetCore.Mvc.ApplicationParts;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);
Console.WriteLine($"CWD: {Directory.GetCurrentDirectory()}");
Console.WriteLine($".env exists: {File.Exists(".env")}");
Console.WriteLine($"ENV R2__AccessKeyId: {Environment.GetEnvironmentVariable("R2__AccessKeyId") is not null}");
Console.WriteLine($"CFG R2:AccessKeyId: {builder.Configuration["R2:AccessKeyId"] is not null}");
builder.Services.AddCloudflareApiClient(builder.Configuration);
builder.Services.AddCloudflareR2Client(builder.Configuration);
var connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRINGTEST");

if (connectionString == null)
{
    throw new NullReferenceException("ConnectionString==null");
}
Console.WriteLine("1");
builder.Services.AddDbContext<AppDbContext>(o=>o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
Console.WriteLine("2");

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
app.UseSwagger();
app.UseSwaggerUI();

app.UseRouting();
app.UseCors(builder => builder
    .WithOrigins("http://localhost:3000")
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials());
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
public partial class Program { }
