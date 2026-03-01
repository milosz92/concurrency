namespace ChannelApiExample.Services;

public class FileCreationBackgroundService : BackgroundService
{
    private readonly IFileCreationChannel _channel;
    private readonly ILogger<FileCreationBackgroundService> _logger;
    private readonly string _outputDirectory;

    public FileCreationBackgroundService(
        IFileCreationChannel channel,
        ILogger<FileCreationBackgroundService> logger,
        IConfiguration configuration)
    {
        _channel = channel;
        _logger = logger;
        
        // Get output directory from configuration or use default
        _outputDirectory = configuration["FileCreation:OutputDirectory"] 
            ?? Path.Combine(Directory.GetCurrentDirectory(), "GeneratedFiles");
        
        // Ensure directory exists
        Directory.CreateDirectory(_outputDirectory);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("File Creation Background Service is starting. Output directory: {OutputDirectory}", _outputDirectory);

        await foreach (var task in _channel.ReadAllAsync(stoppingToken))
        {
            try
            {
                _logger.LogInformation("Processing file creation request {RequestId} for file {FileName}", 
                    task.RequestId, task.FileName);

                // Simulate some processing time - 5 seconds to demonstrate async behavior
                await Task.Delay(5000, stoppingToken);

                // Create the file
                var filePath = Path.Combine(_outputDirectory, task.FileName);
                
                await File.WriteAllTextAsync(filePath, task.Content, stoppingToken);

                _logger.LogInformation("Successfully created file {FileName} for request {RequestId}", 
                    task.FileName, task.RequestId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing file creation request {RequestId} for file {FileName}", 
                    task.RequestId, task.FileName);
            }
        }

        _logger.LogInformation("File Creation Background Service is stopping.");
    }
}
