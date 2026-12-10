using System;
using Amazon.Util.Internal;
using api.Dtos;
using api.Helpers;
using api.IDbService;
using api.IDbServices;
using api.IServices;
using api.Models;
using Cloudflare.NET.R2;
using Cloudflare.NET.R2.Models;
namespace api.Services;

public class MediaUploadService : IMediaUploadService
{
    private readonly IFileDbService _fileDbService;
    private readonly IR2Client _r2Client;
    private readonly IUserDbService _userDbService;
    private const string Bucket ="smart-drive";
    private const long MaxFileSize = 20 * 1024 * 1024;
    private const int MaxFilesPerUser = 100;
    private string[] AllowedMedia = new[] { "image/jpeg", "image/png", "image/webp", "application/pdf", "text/plain", "text/markdown", "text/csv", "application/json",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.oasis.opendocument.text" };
    public MediaUploadService(IR2Client r2Client,IFileDbService fileDbService,IUserDbService userDbService)
    {
        _userDbService=userDbService;
        _fileDbService=fileDbService;
        _r2Client=r2Client;
    }
    public async Task<ResponseDto<UploadFileResponseDto?>> GenerateUrl(UploadFileDto dto,Guid UserId,CancellationToken ct)
    {
        if (!AllowedMedia.Contains(dto.ContentType))
        {
            return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(null,false,"Można dodawać tylko zdjęcia (JPG, PNG, WEBP), PDF, dokumenty (DOCX, XLSX, PPTX, ODT) i pliki tekstowe (TXT, MD, CSV, JSON)");
        }
        if (dto.ContentLength <= 0 || dto.ContentLength > MaxFileSize)
        {
            return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(null,false,"Plik może mieć maksymalnie 20 MB");
        }
        var user = await _userDbService.GetUserByIdAsync(UserId,ct);
        var files = await _fileDbService.GetFilesForUserAsync(UserId,ct);
        if (files.Count >= MaxFilesPerUser)
        {
            return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(null,false,$"Możesz mieć maksymalnie {MaxFilesPerUser} plików");
        }
        if (user?.Role == Models.Enums.RoleEnum.Trial)
        {
            if (files.Count >= TrialService.FileLimit)
            {
                return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(null,false,$"Trial account: you can add up to {TrialService.MaxOwnFiles} files");
            }
            if (dto.ContentLength > TrialService.MaxFileSize)
            {
                return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(null,false,"Trial account: a file can be up to 5 MB");
            }
        }
        var extenstion = dto.ContentType.Split('/')[1];
        var fileId = Guid.NewGuid();
        var key = $"users/{UserId}/{fileId}.{extenstion}";
        var file =  new FileEntity()
        {
            Id=fileId,
            ContentLength=dto.ContentLength,
            ContentType=dto.ContentType,
            UserId=UserId,
            Key=key,
            FileName=dto.Name
            
        };
        var url = _r2Client.CreatePresignedPutUrl(Bucket,new PresignedPutRequest(
            Key:key,
            ExpiresAfter:TimeSpan.FromMinutes(10),
            ContentType:dto.ContentType,
            ContentLength:dto.ContentLength
        ));
        
        var fileService = await _fileDbService.UploadFile(file,ct);
        return ResponseHelper.GenerateResponse<UploadFileResponseDto?>(new UploadFileResponseDto(){Url=url,FileId=fileId},true,"success");
    }

    public async Task<ResponseDto<FileEntity?>> UploadDone(Guid FileId,Guid UserId,CancellationToken ct)
    {
        var file = await _fileDbService.GetFileByIdAsync(FileId,ct);
        if (file == null || file.UserId != UserId)
        {
            return ResponseHelper.GenerateResponse<FileEntity?>(null,false,"File not found");
        }
        if (file.Status == Models.Enums.FileStatus.added)
        {
            return ResponseHelper.GenerateResponse<FileEntity?>(null,false,"File already added");
        }
        var result = await _r2Client.ListObjectsAsync(Bucket, prefix: file.Key);
        var obj = result.Data.FirstOrDefault(o => o.Key == file.Key);

        if (obj is null)
            throw new Exception();

        if (obj.Size != file.ContentLength)
        {
            await _r2Client.DeleteObjectAsync(Bucket, file.Key); 
            throw new Exception();
        }
        file.Status=Models.Enums.FileStatus.added;
        var downloadUrl = _r2Client.CreatePresignedGetUrl(Bucket, new PresignedGetRequest(
        Key: file.Key,
        ExpiresAfter: TimeSpan.FromMinutes(15)
        ));
        file.FileUrl=downloadUrl;
        var fileE = await _fileDbService.UpdateFileAsync(file,ct);
        return ResponseHelper.GenerateResponse<FileEntity?>(file,true,"success");
    }
}
