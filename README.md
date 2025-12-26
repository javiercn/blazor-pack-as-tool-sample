# MyTool - Blazor Web App as a .NET Tool

A sample demonstrating how to package an ASP.NET Core Blazor Web App with server interactivity as a .NET tool.

## Installation

### As a Global Tool

```bash
dotnet tool install -g MyTool --add-source ./src/MyTool/nupkg
```

### As a Local Tool

```bash
dotnet new tool-manifest  # if you don't have one already
dotnet tool install MyTool --local --add-source ./src/MyTool/nupkg
```

## Usage

```bash
# Run with default settings (port 6200)
mytool

# Specify a custom port
mytool --port 8080

# Launch browser automatically
mytool --launch-browser

# Show verbose output from web server
mytool --verbose

# Show help
mytool --help
```

### Command Line Options

| Option | Short | Description | Default |
|--------|-------|-------------|---------|
| `--port` | `-p` | Port to listen on | 6200 |
| `--launch-browser` | `-l` | Launch the default browser | false |
| `--verbose` | `-v` | Show verbose output from web server | false |
| `--help` | `-h` | Show help message | - |

## How It Works

1. The tool packages a published Blazor Web App in the `site` subfolder
2. When run, it launches the Blazor app as a separate process
3. Configuration is passed via environment variables (`ASPNETCORE_URLS`, `ASPNETCORE_CONTENTROOT`, `PARENT_PID`)
4. The web app monitors the parent process and shuts down if the tool exits
5. The tool handles Ctrl+C gracefully

## Building from Source

```bash
# Build
dotnet build

# Pack
dotnet pack --project src/MyTool

# Test without installing
dotnet run --project src/MyTool
```

## Project Structure

```
BlazorWebAppAsTool/
├── src/
│   ├── MyTool/                    # .NET Tool (console app)
│   │   ├── Program.cs             # Tool entry point - launches the site
│   │   └── MyTool.csproj          # PackAsTool configuration
│   └── MyTool.Web/                # Blazor Web App
│       ├── Program.cs             # Standard Blazor app entry point
│       ├── ParentProcessMonitor.cs # Monitors parent and shuts down if it exits
│       └── Components/            # Razor components
├── docs/
│   └── TUTORIAL.md                # Comprehensive tutorial
└── README.md
```

## License

MIT
