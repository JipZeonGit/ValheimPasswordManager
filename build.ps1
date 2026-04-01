$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root
try {
    New-Item -ItemType Directory -Force .appdata\NuGet | Out-Null
    New-Item -ItemType Directory -Force .nuget\packages | Out-Null

    if (-not (Test-Path .appdata\NuGet\NuGet.Config)) {
        $xml = @(
            '<?xml version="1.0" encoding="utf-8"?>'
            '<configuration>'
            '  <packageSources>'
            '    <clear />'
            '  </packageSources>'
            '</configuration>'
        ) -join "`r`n"
        $xml | Set-Content -Path .appdata\NuGet\NuGet.Config -Encoding UTF8
    }

    $env:APPDATA = (Resolve-Path '.appdata').Path
    $env:DOTNET_CLI_HOME = (Resolve-Path '.').Path
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    $env:NUGET_PACKAGES = Join-Path (Resolve-Path '.').Path '.nuget\packages'

    dotnet build .\src\ValheimPasswordManager\ValheimPasswordManager.csproj -c Debug --configfile .\.appdata\NuGet\NuGet.Config
}
finally {
    Pop-Location
}
