# Build both Windows Forms tools with the .NET Framework C# compiler.
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 before building.' }
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path dist -Force | Out-Null
    & $compiler /nologo /target:winexe /win32icon:src\lighthouse.ico /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.IO.Compression.dll /out:dist\LighthouseWizard.exe src\Wizard.cs
    if ($LASTEXITCODE -ne 0) { throw 'Wizard build failed.' }
    & $compiler /nologo /target:winexe /win32icon:src\lighthouse.ico /out:dist\AuroraCheck.exe src\AuroraCheck.cs
    if ($LASTEXITCODE -ne 0) { throw 'Diagnostic tool build failed.' }
    Write-Output 'Built dist\LighthouseWizard.exe and dist\AuroraCheck.exe'
} finally {
    Pop-Location
}
