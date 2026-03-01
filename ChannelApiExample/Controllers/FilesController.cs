using ChannelApiExample.Models;
using ChannelApiExample.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChannelApiExample.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly IFileCreationChannel _channel;
    private readonly ILogger<FilesController> _logger;
    private readonly IConfiguration _configuration;

    public FilesController(
        IFileCreationChannel channel,
        ILogger<FilesController> logger,
        IConfiguration configuration)
    {
        _channel = channel;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Triggers asynchronous file creation. Returns immediately with 202 Accepted.
    /// The file will be created by a background service.
    /// </summary>
    /// <param name="request">File creation request containing filename and content</param>
    /// <returns>202 Accepted with request tracking information</returns>
    [HttpPost("create")]
    [ProducesResponseType(typeof(FileCreationResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFile([FromBody] FileCreationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            return BadRequest(new { error = "FileName is required" });
        }

        // Sanitize filename to prevent directory traversal
        var sanitizedFileName = Path.GetFileName(request.FileName);
        
        if (string.IsNullOrWhiteSpace(sanitizedFileName))
        {
            return BadRequest(new { error = "Invalid filename" });
        }

        // Create a task and enqueue it to the channel
        var task = new FileCreationTask
        {
            FileName = sanitizedFileName,
            Content = request.Content ?? $"File created at {DateTime.UtcNow:O}"
        };

        _logger.LogInformation("Enqueueing file creation request {RequestId} for file {FileName}", 
            task.RequestId, task.FileName);

        // Write to channel (this is fast and non-blocking)
        await _channel.EnqueueAsync(task);

        var response = new FileCreationResponse
        {
            RequestId = task.RequestId,
            Message = "File creation request has been queued for processing",
            FileName = sanitizedFileName
        };

        // Return 202 Accepted - the work is queued but not yet complete
        return AcceptedAtAction(nameof(CheckFileStatus), new { fileName = sanitizedFileName }, response);
    }

    /// <summary>
    /// Check if a file has been created by the background service
    /// </summary>
    /// <param name="fileName">Name of the file to check</param>
    /// <returns>File status information</returns>
    [HttpGet("status/{fileName}")]
    [ProducesResponseType(typeof(FileStatusResponse), StatusCodes.Status200OK)]
    public IActionResult CheckFileStatus(string fileName)
    {
        var sanitizedFileName = Path.GetFileName(fileName);
        
        if (string.IsNullOrWhiteSpace(sanitizedFileName))
        {
            return BadRequest(new { error = "Invalid filename" });
        }

        var outputDirectory = _configuration["FileCreation:OutputDirectory"] 
            ?? Path.Combine(Directory.GetCurrentDirectory(), "GeneratedFiles");
        
        var filePath = Path.Combine(outputDirectory, sanitizedFileName);
        var fileExists = System.IO.File.Exists(filePath);

        var response = new FileStatusResponse
        {
            FileName = sanitizedFileName,
            Exists = fileExists
        };

        if (fileExists)
        {
            var fileInfo = new FileInfo(filePath);
            response.FilePath = filePath;
            response.CreatedAt = fileInfo.CreationTimeUtc;
            response.SizeInBytes = fileInfo.Length;
        }

        return Ok(response);
    }

    /// <summary>
    /// List all generated files
    /// </summary>
    /// <returns>List of generated files</returns>
    [HttpGet("list")]
    [ProducesResponseType(typeof(IEnumerable<FileStatusResponse>), StatusCodes.Status200OK)]
    public IActionResult ListFiles()
    {
        var outputDirectory = _configuration["FileCreation:OutputDirectory"] 
            ?? Path.Combine(Directory.GetCurrentDirectory(), "GeneratedFiles");

        if (!Directory.Exists(outputDirectory))
        {
            return Ok(Array.Empty<FileStatusResponse>());
        }

        var files = Directory.GetFiles(outputDirectory)
            .Select(filePath =>
            {
                var fileInfo = new FileInfo(filePath);
                return new FileStatusResponse
                {
                    FileName = fileInfo.Name,
                    Exists = true,
                    FilePath = filePath,
                    CreatedAt = fileInfo.CreationTimeUtc,
                    SizeInBytes = fileInfo.Length
                };
            })
            .ToList();

        return Ok(files);
    }
}
