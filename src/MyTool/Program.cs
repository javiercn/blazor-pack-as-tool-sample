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

        Console.WriteLine($"Starting MyTool web server on port {options.Port}...");
        Console.WriteLine($"URL: http://localhost:{options.Port}");

        if (options.LaunchBrowser)
        {
            LaunchBrowser($"http://localhost:{options.Port}");
        }

        // TODO: Start web host (next step)
        Console.WriteLine("Press Ctrl+C to stop the server.");
        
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
