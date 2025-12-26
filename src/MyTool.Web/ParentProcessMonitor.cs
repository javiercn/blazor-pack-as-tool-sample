using System.Diagnostics;

namespace MyTool.Web;

/// <summary>
/// Background service that monitors a parent process and shuts down the application when the parent exits.
/// This ensures the web app doesn't become orphaned when the tool host terminates.
/// </summary>
public class ParentProcessMonitor : BackgroundService
{
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<ParentProcessMonitor> _logger;
    private readonly int? _parentProcessId;

    public ParentProcessMonitor(
        IHostApplicationLifetime lifetime,
        ILogger<ParentProcessMonitor> logger,
        IConfiguration configuration)
    {
        _lifetime = lifetime;
        _logger = logger;

        // Read parent PID from environment variable
        var parentPidString = configuration["PARENT_PID"];
        if (int.TryParse(parentPidString, out var parentPid))
        {
            _parentProcessId = parentPid;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_parentProcessId is null)
        {
            _logger.LogDebug("No parent process ID configured, parent monitoring disabled");
            return;
        }

        _logger.LogInformation("Monitoring parent process {ParentPid}", _parentProcessId);

        try
        {
            var parentProcess = Process.GetProcessById(_parentProcessId.Value);

            // Poll periodically to check if parent is still running
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);

                if (parentProcess.HasExited)
                {
                    _logger.LogInformation("Parent process {ParentPid} has exited, shutting down", _parentProcessId);
                    _lifetime.StopApplication();
                    return;
                }
            }
        }
        catch (ArgumentException)
        {
            // Process not found - parent already exited
            _logger.LogWarning("Parent process {ParentPid} not found, shutting down", _parentProcessId);
            _lifetime.StopApplication();
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
    }
}
