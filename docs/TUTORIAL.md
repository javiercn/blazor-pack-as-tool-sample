# Packing an ASP.NET Core Blazor Web App as a .NET Tool

This tutorial demonstrates how to package a Blazor Web App with server interactivity as a .NET tool. The approach uses a two-project architecture where a console host application launches the Blazor app as a separate process.

## Architecture Overview

The solution consists of two projects:

1. **MyTool** - A .NET console application packaged as a tool. It launches the Blazor web app as a subprocess with environment variables for configuration.
2. **MyTool.Web** - A standard Blazor Web App with server interactivity.

![Architecture Overview](images/architecture-overview.svg)

The key design principle is that the tool does **not** reference the web project's assembly directly. Instead, during build, the web project is published to a `site/` subfolder. At runtime, the tool locates and launches the web app's executable, passing configuration through environment variables.

This approach has several advantages:
- Clean separation between the tool host and web application
- The web app runs in its own process with proper isolation
- Configuration is handled through standard ASP.NET Core environment variables
- The web app can be developed and tested independently

## Project Structure

![Project Structure](images/project-structure.svg)

The solution layout:

```
BlazorWebAppAsTool/
├── BlazorWebAppAsTool.sln
├── README.md
├── docs/
│   ├── TUTORIAL.md
│   └── images/
│       ├── architecture-overview.svg
│       ├── project-structure.svg
│       └── build-pack-flow.svg
└── src/
    ├── MyTool/                    # .NET Tool host
    │   ├── MyTool.csproj
    │   └── Program.cs
    └── MyTool.Web/                # Blazor Web App
        ├── MyTool.Web.csproj
        ├── Program.cs
        ├── Properties/
        │   └── launchSettings.json
        ├── wwwroot/
        │   ├── app.css
        │   └── favicon.png
        └── Components/
            ├── App.razor
            ├── Routes.razor
            ├── _Imports.razor
            ├── Layout/
            │   ├── MainLayout.razor
            │   └── NavMenu.razor
            └── Pages/
                ├── Counter.razor
                ├── Home.razor
                └── NotFound.razor
```

## Creating the Blazor Web App (MyTool.Web)

Create a standard Blazor Web App with server interactivity. This project requires no special modifications—the standard template works as-is because all runtime configuration is provided via environment variables.

### MyTool.Web.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>
  </PropertyGroup>

</Project>
```

### Program.cs

The standard Blazor Web App entry point. ASP.NET Core automatically reads `ASPNETCORE_URLS` and `ASPNETCORE_CONTENTROOT` environment variables, so no code changes are needed:

```csharp
using MyTool.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
```

### Components/App.razor

The root component that sets up the HTML document structure:

```razor
<!DOCTYPE html>
<html lang="en">

<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <base href="/" />
    <ResourcePreloader />
    <link rel="stylesheet" href="@Assets["lib/bootstrap/dist/css/bootstrap.min.css"]" />
    <link rel="stylesheet" href="@Assets["app.css"]" />
    <link rel="stylesheet" href="@Assets["MyTool.Web.styles.css"]" />
    <ImportMap />
    <link rel="icon" type="image/png" href="favicon.png" />
    <HeadOutlet />
</head>

<body>
    <Routes />
    <ReconnectModal />
    <script src="@Assets["_framework/blazor.web.js"]"></script>
</body>

</html>
```

### Components/Routes.razor

The router configuration:

```razor
<Router AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(Pages.NotFound)">
    <Found Context="routeData">
        <RouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)" />
        <FocusOnNavigate RouteData="routeData" Selector="h1" />
    </Found>
</Router>
```

### Components/Pages/Home.razor

A simple home page:

```razor
@page "/"

<PageTitle>Home</PageTitle>

<h1>Hello, world!</h1>

Welcome to your new app.
```

### Components/Pages/Counter.razor

The counter page demonstrates server interactivity with `@rendermode InteractiveServer`:

```razor
@page "/counter"
@rendermode InteractiveServer

<PageTitle>Counter</PageTitle>

<h1>Counter</h1>

<p role="status">Current count: @currentCount</p>

<button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

@code {
    private int currentCount = 0;

    private void IncrementCount()
    {
        currentCount++;
    }
}
```

## Creating the Tool Host (MyTool)

The tool host is a console application that:
1. Parses command-line arguments
2. Locates the published web app in the `site/` subfolder
3. Launches it as a subprocess with environment variables
4. Forwards stdout/stderr to the console
5. Handles graceful shutdown on Ctrl+C

### Program.cs

```csharp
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
```

Key implementation details:

- **`AppContext.BaseDirectory`** - Returns the directory containing the tool's DLL, which is where the `site/` folder is located
- **Cross-platform support** - Checks `OperatingSystem.IsWindows()` to use the correct executable name
- **Environment variables** - `ASPNETCORE_URLS`, `ASPNETCORE_CONTENTROOT`, and `ASPNETCORE_ENVIRONMENT` configure the web app without modifying its code
- **Output forwarding** - Uses `RedirectStandardOutput` and `BeginOutputReadLine` to show web app logs
- **Graceful shutdown** - `Console.CancelKeyPress` handler kills the process tree when Ctrl+C is pressed

## MSBuild Configuration

The MSBuild configuration in `MyTool.csproj` handles three responsibilities:

1. **Tool packaging** - Configure the project as a .NET tool
2. **Web app publishing** - Publish MyTool.Web to a `site/` subfolder during build
3. **Package inclusion** - Include the `site/` folder in the NuGet package

![Build and Pack Flow](images/build-pack-flow.svg)

### MyTool.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    
    <!-- .NET Tool Configuration -->
    <PackAsTool>true</PackAsTool>
    <ToolCommandName>mytool</ToolCommandName>
    <PackageOutputPath>./nupkg</PackageOutputPath>
    
    <!-- Package Metadata -->
    <PackageId>MyTool</PackageId>
    <Version>1.0.0</Version>
    <Authors>Sample</Authors>
    <Description>A sample .NET tool that hosts a Blazor Web App with server interactivity</Description>
    <PackageReadmeFile>README.md</PackageReadmeFile>
    
    <!-- Path to the web project -->
    <WebProjectPath>$(MSBuildThisFileDirectory)..\MyTool.Web\MyTool.Web.csproj</WebProjectPath>
  </PropertyGroup>

  <!-- Include README in the package -->
  <ItemGroup>
    <None Include="..\..\README.md" Pack="true" PackagePath="\" />
  </ItemGroup>

  <!-- Publish MyTool.Web to site subfolder during build -->
  <Target Name="PublishWebSite" AfterTargets="Build">
    <PropertyGroup>
      <SiteOutputPath>$(MSBuildThisFileDirectory)$(OutputPath)site\</SiteOutputPath>
    </PropertyGroup>
    <Message Importance="High" Text="Publishing MyTool.Web to $(SiteOutputPath)..." />
    <Exec Command="dotnet publish &quot;$(WebProjectPath)&quot; -c $(Configuration) -o &quot;$(SiteOutputPath)&quot;" />
  </Target>

  <!-- Also publish during Publish target -->
  <Target Name="PublishWebSiteOnPublish" AfterTargets="Publish">
    <PropertyGroup>
      <SitePublishOutputPath>$(PublishDir)site\</SitePublishOutputPath>
    </PropertyGroup>
    <Message Importance="High" Text="Publishing MyTool.Web to $(SitePublishOutputPath)..." />
    <Exec Command="dotnet publish &quot;$(WebProjectPath)&quot; -c $(Configuration) -o &quot;$(SitePublishOutputPath)&quot;" />
  </Target>

  <!-- Include the site folder in the package (during pack) -->
  <Target Name="IncludeSiteInPackage" BeforeTargets="GenerateNuspec" DependsOnTargets="PublishWebSite">
    <ItemGroup>
      <_SiteFiles Include="$(MSBuildThisFileDirectory)$(OutputPath)site\**\*" />
      <Content Include="@(_SiteFiles)" Pack="true" PackagePath="tools\$(TargetFramework)\any\site\%(RecursiveDir)%(Filename)%(Extension)" />
    </ItemGroup>
  </Target>

</Project>
```

### Explanation of MSBuild Targets

#### PublishWebSite (AfterTargets="Build")

Runs after the tool is built. It publishes MyTool.Web to `bin/Debug/net10.0/site/` (or Release). This ensures the site is available when running with `dotnet run`.

Key points:
- Uses `$(MSBuildThisFileDirectory)` prefix for absolute paths (required because `$(OutputPath)` is relative)
- Inherits the same configuration (`-c $(Configuration)`) as the parent build

#### PublishWebSiteOnPublish (AfterTargets="Publish")

Runs when you explicitly publish the tool (e.g., `dotnet publish`). Publishes MyTool.Web to the tool's publish output directory.

#### IncludeSiteInPackage (BeforeTargets="GenerateNuspec")

Runs during `dotnet pack`. It:
1. Depends on `PublishWebSite` to ensure the site is built
2. Includes all files from the `site/` folder
3. Places them at `tools/net10.0/any/site/` in the package (matching the standard .NET tool layout)

## Testing the Tool

### Testing with dotnet run

During development, use `dotnet run` to test without packaging:

```powershell
cd src/MyTool
dotnet run -- --port 5001 --launch-browser
```

The `--` separates `dotnet run` arguments from arguments passed to your tool.

Expected output:
```
Starting MyTool web server...
Site directory: D:\work\samples\BlazorWebAppAsTool\src\MyTool\bin\Debug\net10.0\site
URL: http://localhost:5001

Press Ctrl+C to stop the server.
```

Navigate to http://localhost:5001/counter and verify that the counter button increments the count (confirming server interactivity works).

### Testing as a Local Tool

To test the full tool packaging experience without publishing to NuGet:

1. **Pack the tool:**
   ```powershell
   cd src/MyTool
   dotnet pack
   ```
   This creates `src/MyTool/nupkg/MyTool.1.0.0.nupkg`

2. **Create a tool manifest** (if you don't have one):
   ```powershell
   cd ../..  # Return to solution root
   dotnet new tool-manifest
   ```

3. **Install the tool locally:**
   ```powershell
   dotnet tool install --local MyTool --add-source ./src/MyTool/nupkg
   ```

4. **Run the tool:**
   ```powershell
   dotnet tool run mytool -- --port 5002
   ```
   Or use the shorter form (if the tool is on PATH):
   ```powershell
   dotnet mytool --port 5002
   ```

5. **Verify functionality:**
   - Open http://localhost:5002 in a browser
   - Navigate to the Counter page
   - Click the button and confirm the count increments

6. **Uninstall when done:**
   ```powershell
   dotnet tool uninstall --local MyTool
   ```

## Summary

This tutorial demonstrated how to package a Blazor Web App with server interactivity as a .NET tool using a two-project architecture:

1. **MyTool.Web** - A standard Blazor Web App that requires no modifications. It receives configuration through environment variables at runtime.

2. **MyTool** - A console application that:
   - Is packaged as a .NET tool (`PackAsTool=true`)
   - Publishes MyTool.Web to a `site/` subfolder during build
   - Includes the `site/` folder in the NuGet package
   - Launches the web app as a subprocess with environment variables
   - Provides CLI options for port, browser launch, and help

The key insight is that the tool and web app are separate processes. The tool doesn't reference the web project's assembly—it only includes the published output and launches it at runtime. This provides clean separation, easy configuration, and standard ASP.NET Core behavior.

This pattern can be extended to package any ASP.NET Core application (Web API, MVC, etc.) as a .NET tool.
