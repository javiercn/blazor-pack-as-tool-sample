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
# Run with default settings (port 5000)
mytool

# Specify a custom port
mytool --port 8080

# Launch browser automatically
mytool --launch-browser

# Show help
mytool --help
```

### Command Line Options

| Option | Short | Description | Default |
|--------|-------|-------------|---------|
| `--port` | `-p` | Port to listen on | 5000 |
| `--launch-browser` | `-l` | Launch the default browser | false |
| `--help` | `-h` | Show help message | - |

## How It Works

1. The tool packages a published Blazor Web App in the `site` subfolder
2. When run, it launches the Blazor app as a separate process
3. Configuration is passed via environment variables (`ASPNETCORE_URLS`, `ASPNETCORE_CONTENTROOT`)
4. The tool forwards stdout/stderr and handles Ctrl+C gracefully

## Building from Source

```bash
# Build
dotnet build

# Pack
dotnet pack --project src/MyTool

# Test without installing
dotnet run --project src/MyTool -- --port 5000
```

## Project Structure

```
BlazorWebAppAsTool/
├── src/
│   ├── MyTool/           # .NET Tool (console app)
│   │   ├── Program.cs    # Tool entry point - launches the site
│   │   └── MyTool.csproj # PackAsTool configuration
│   └── MyTool.Web/       # Blazor Web App
│       ├── Program.cs    # Standard Blazor app entry point
│       └── Components/   # Razor components
└── README.md
```

## License

MIT
