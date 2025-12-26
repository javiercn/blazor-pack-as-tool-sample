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

        // Set content root to the directory where the tool is running from
        var contentRoot = AppContext.BaseDirectory;
        
        Console.WriteLine($"Starting MyTool web server...");
        Console.WriteLine($"Content root: {contentRoot}");
        Console.WriteLine($"URL: http://localhost:{options.Port}");
        Console.WriteLine();
        Console.WriteLine("Press Ctrl+C to stop the server.");

        if (options.LaunchBrowser)
        {
            // Launch browser after a short delay to ensure server is ready
            Task.Run(async () =>
            {
                await Task.Delay(1000);
                LaunchBrowser($"http://localhost:{options.Port}");
            });
        }

        // Start the web host
        var app = MyTool.Web.Program.CreateWebApplication(args, options.Port, contentRoot);
        app.Run();
        
        return 0;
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
