using System.Net.Http.Headers;
using api.Dtos;
using api.Helpers;
using api.IDbService;
using api.IDbServices;
using api.Models;
using api.Models.Enums;
using Cloudflare.NET.R2;
using Cloudflare.NET.R2.Models;

namespace api.Services;

public class TrialService
{
    public const int MaxOwnFiles = 5;
    public const long MaxFileSize = 5 * 1024 * 1024;
    private const string Bucket = "smart-drive";

    private static readonly (string Name,string ContentType)[] DemoFiles =
    {
        ("house-with-red-roof.png","image/png"),
        ("solar-system.pdf","application/pdf"),
        ("pancake-recipe.txt","text/plain"),
        ("git-notes.md","text/markdown"),
        ("monthly-expenses.csv","text/csv"),
    };

    public static int FileLimit => DemoFiles.Length + MaxOwnFiles;

    private readonly IUserDbService _userDbService;
    private readonly IRefreshTokenDbService _refreshTokenDbService;
    private readonly IFileDbService _fileDbService;
    private readonly IR2Client _r2Client;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AiQueue _aiQueue;
    private readonly ILogger<TrialService> _logger;

    public TrialService(IUserDbService userDbService,IRefreshTokenDbService refreshTokenDbService,IFileDbService fileDbService,
        IR2Client r2Client,IHttpClientFactory httpClientFactory,AiQueue aiQueue,ILogger<TrialService> logger)
    {
        _userDbService=userDbService;
        _refreshTokenDbService=refreshTokenDbService;
        _fileDbService=fileDbService;
        _r2Client=r2Client;
        _httpClientFactory=httpClientFactory;
        _aiQueue=aiQueue;
        _logger=logger;
    }

    public async Task<ResponseDto<LoginServiceResponseDto?>> CreateTrialUser(CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id=id,
            Name=$"TestUser-{id.ToString("N")[..8]}",
            Email=$"trial-{id:N}@trial.local",
            PasswordHash=PasswordHasher.PasswordHash(Guid.NewGuid().ToString("N")),
            Role=RoleEnum.Trial
        };
        if (await _userDbService.AddUserAsync(user,ct) == null)
        {
            return ResponseHelper.GenerateResponse<LoginServiceResponseDto?>(null,false,"Could not create a trial account");
        }

        foreach (var (name,contentType) in DemoFiles)
        {
            try
            {
                await AddDemoFile(user.Id,name,contentType,ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,"Nie udało się dodać przykładowego pliku {Name}",name);
            }
        }

        var (refreshTokenPlain,refreshTokenHash,expAt) = JWT.GenerateRefreshToken();
        await _refreshTokenDbService.AddRefreshTokenAsync(new RefreshToken(){ExpAt=expAt,Hash=refreshTokenHash,UserId=user.Id},ct);

        return ResponseHelper.GenerateResponse<LoginServiceResponseDto?>(new LoginServiceResponseDto()
        {
            accessToken=JWT.GenerateAccessToken(user),
            refreshTokenPlain=refreshTokenPlain,
            refreshTokenExpAt=expAt
        },true,"success");
    }

    private async Task AddDemoFile(Guid userId,string name,string contentType,CancellationToken ct)
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory,"DemoFiles",name),ct);
        var fileId = Guid.NewGuid();
        var key = $"users/{userId}/{fileId}{Path.GetExtension(name)}";

        var uploadUrl = _r2Client.CreatePresignedPutUrl(Bucket,new PresignedPutRequest(
            Key:key,
            ExpiresAfter:TimeSpan.FromMinutes(10),
            ContentType:contentType,
            ContentLength:bytes.Length
        ));
        using var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var response = await _httpClientFactory.CreateClient().PutAsync(uploadUrl,content,ct);
        response.EnsureSuccessStatusCode();

        var downloadUrl = _r2Client.CreatePresignedGetUrl(Bucket,new PresignedGetRequest(
            Key:key,
            ExpiresAfter:TimeSpan.FromMinutes(15)
        ));
        await _fileDbService.UploadFile(new FileEntity()
        {
            Id=fileId,
            UserId=userId,
            Key=key,
            FileName=name,
            ContentType=contentType,
            ContentLength=bytes.Length,
            FileUrl=downloadUrl,
            Status=FileStatus.added
        },ct);
        _aiQueue.Add(new AiJob(downloadUrl,fileId.ToString(),contentType,userId.ToString()));
    }
}
