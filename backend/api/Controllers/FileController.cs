using System.Security.Claims;
using api.Dtos;
using api.IServices;
using api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace api.Controllers
{
    [Route("api/files")]
    [ApiController]
    public class FileController : ControllerBase
    {
        private readonly IMediaUploadService _uploadService;
        private readonly IAiService _aiService;
        private readonly IFileService _fileService;
        private readonly AiQueue _aiQueue;

        public FileController(IMediaUploadService mediaUploadService,IAiService aiService,IFileService fileService,AiQueue aiQueue)
        {
            _uploadService=mediaUploadService;
            _aiService=aiService;
            _fileService=fileService;
            _aiQueue=aiQueue;
        }
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile([FromBody] UploadFileDto Dto,CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(userId==null || String.IsNullOrWhiteSpace(userId))
            {
                return NotFound("Not logged");
            }
            Guid userIdGuid = Guid.Parse(userId);
            var serviceResult = await _uploadService.GenerateUrl(Dto,userIdGuid,ct);
            return Ok(serviceResult);
        }
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("upload-done/{fileId:guid}")]
        public async Task<IActionResult> UploadFileDone(Guid fileId,CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(userId==null || String.IsNullOrWhiteSpace(userId))
            {
                return NotFound("Not logged");
            }
            var serviceResult = await _uploadService.UploadDone(fileId,Guid.Parse(userId),ct);
            if (serviceResult.Success == true)
            {
                _aiQueue.Add(new AiJob(serviceResult.Data!.FileUrl!,fileId.ToString(),serviceResult.Data.ContentType!,userId));
            }
            return Ok(serviceResult);
        }
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("search")]
        [EnableRateLimiting("search")]
        public async Task<IActionResult> UploadFileDone([FromQuery] string queryParam,CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(userId==null || String.IsNullOrWhiteSpace(userId))
            {
                return NotFound("Not logged");
            }
            var serviceResult = await _aiService.SearchFiles(queryParam,userId.ToString());
            
            return Ok(serviceResult);
        }
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("me")]
        public async Task<IActionResult> GetFiles(CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(userId==null || String.IsNullOrWhiteSpace(userId))
            {
                return NotFound("Not logged");
            }
            var serviceResult = await _fileService.GetFilesForUser(Guid.Parse(userId),ct);
            return Ok(serviceResult);
        }

    }
}
