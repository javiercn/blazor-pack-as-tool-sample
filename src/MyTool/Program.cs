using System.Diagnostics;

namespace MyTool;

public class Program
{
    public static int Main(string[] args)
    {
        var options = ParseArguments(args);
        
        if (options.ShowHelp)
        {
            PrintHelp();
            return 0;
        }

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

        var url = $"http://localhost:{options.Port}";
        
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

        using var process = new Process { StartInfo = processStartInfo };
        
        // Forward output to console
        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null) Console.WriteLine(e.Data);
        };
        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data != null) Console.Error.WriteLine(e.Data);
        };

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

        if (options.LaunchBrowser)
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

    private static ToolOptions ParseArguments(string[] args)
    {
        var options = new ToolOptions();

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--port":
                case "-p":
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int port))
                    {
                        options.Port = port;
                        i++;
                    }
                    break;
                case "--launch-browser":
                case "-l":
                    options.LaunchBrowser = true;
                    break;
                case "--help":
                case "-h":
                case "-?":
                    options.ShowHelp = true;
                    break;
            }
        }

        return options;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("MyTool - Blazor Web App as a .NET Tool");
        Console.WriteLine();
        Console.WriteLine("Usage: mytool [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --port, -p <port>     Port to listen on (default: 5000)");
        Console.WriteLine("  --launch-browser, -l  Launch the default browser");
        Console.WriteLine("  --help, -h, -?        Show this help message");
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

public class ToolOptions
{
    public int Port { get; set; } = 5000;
    public bool LaunchBrowser { get; set; } = false;
    public bool ShowHelp { get; set; } = false;
}
