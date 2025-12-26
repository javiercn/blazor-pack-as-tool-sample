using System.CommandLine;
using System.Diagnostics;

namespace MyTool;

public class Program
{
    public static int Main(string[] args)
    {
        var portOption = new Option<int>("--port", "-p")
        {
            Description = "Port to listen on",
            DefaultValueFactory = _ => 6200
        };

        var launchBrowserOption = new Option<bool>("--launch-browser", "-l")
        {
            Description = "Launch the default browser"
        };

        var verboseOption = new Option<bool>("--verbose", "-v")
        {
            Description = "Show verbose output from the web server"
        };

        var rootCommand = new RootCommand("MyTool - Blazor Web App as a .NET Tool")
        {
            portOption,
            launchBrowserOption,
            verboseOption
        };

        rootCommand.SetAction(parseResult =>
        {
            var port = parseResult.GetValue(portOption);
            var launchBrowser = parseResult.GetValue(launchBrowserOption);
            var verbose = parseResult.GetValue(verboseOption);
            return RunServer(port, launchBrowser, verbose);
        });

        return rootCommand.Parse(args).Invoke();
    }

    private static int RunServer(int port, bool launchBrowser, bool verbose)
    {
        // Set content root relative to where the tool is running from
        var baseDirectory = AppContext.BaseDirectory;
        var siteDirectory = Path.Combine(baseDirectory, "site");
        var siteExePath = Path.Combine(siteDirectory, "MyTool.Web.exe");

        // On non-Windows, the executable doesn't have .exe extension
        if (!OperatingSystem.IsWindows())
        {
            siteExePath = Path.Combine(siteDirectory, "MyTool.Web");
        }

        if (!File.Exists(siteExePath))
        {
            Console.Error.WriteLine($"Error: Site executable not found at: {siteExePath}");
            Console.Error.WriteLine("Make sure the tool was built/published correctly.");
            return 1;
        }

        var url = $"http://localhost:{port}";
        var parentPid = Environment.ProcessId;

        Console.WriteLine($"Starting MyTool web server...");
        Console.WriteLine($"Site directory: {siteDirectory}");
        Console.WriteLine($"URL: {url}");
        Console.WriteLine();
        Console.WriteLine("Press Ctrl+C to stop the server.");

        // Set up the process to run the site
        var processStartInfo = new ProcessStartInfo
        {
            FileName = siteExePath,
            WorkingDirectory = siteDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        // Configure via environment variables
        processStartInfo.Environment["ASPNETCORE_URLS"] = url;
        processStartInfo.Environment["ASPNETCORE_CONTENTROOT"] = siteDirectory;
        processStartInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        processStartInfo.Environment["PARENT_PID"] = parentPid.ToString();

        using var process = new Process { StartInfo = processStartInfo };

        // Forward output to console only if verbose mode is enabled
        if (verbose)
        {
            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null) Console.WriteLine(e.Data);
            };
            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null) Console.Error.WriteLine(e.Data);
            };
        }
        else
        {
            // Discard output but still read to prevent buffer blocking
            process.OutputDataReceived += (sender, e) => { };
            process.ErrorDataReceived += (sender, e) => { };
        }

        // Handle Ctrl+C to gracefully stop the site process
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\nStopping server...");
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (launchBrowser)
        {
            // Launch browser after a short delay to ensure server is ready
            Task.Run(async () =>
            {
                await Task.Delay(2000);
                LaunchBrowser(url);
            });
        }

        process.WaitForExit();

        return process.ExitCode;
    }

    private static void LaunchBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to launch browser: {ex.Message}");
        }
    }
}
