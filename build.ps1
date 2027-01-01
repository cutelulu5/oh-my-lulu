[CmdletBinding()]
param(
    [switch]$Verify,
    [switch]$DesktopTest,
    [switch]$Preview,
    [switch]$StageOnly,
    [switch]$Package,
    [switch]$InstallerTest,
    [string]$MakeNSIS
)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) {
        $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    }
    if (-not (Test-Path -LiteralPath $compiler)) { throw 'Missing .NET Framework 4.x C# compiler.' }
    New-Item -ItemType Directory -Path build -Force | Out-Null
    $common = @('/nologo', '/optimize+', '/unsafe', '/platform:anycpu', '/codepage:65001', '/utf8output',
        '/warn:4', '/warnaserror+', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
        '/win32manifest:Desktop\app.manifest')
    $sources = Get-ChildItem -LiteralPath Desktop -File -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
    & $compiler @common /target:exe /main:Lulu.Preview /out:build\Preview.exe @sources Tests\Preview.cs
    if ($LASTEXITCODE) { throw 'Could not build the asset tool.' }
    if ($Preview) { & .\build\Preview.exe } else { & .\build\Preview.exe icon }
    if ($LASTEXITCODE) { throw 'Could not render the assets.' }
    if ($Preview) {
        & $compiler @common /target:exe /main:Lulu.Animation /out:build\Animation.exe @sources Tests\Animation.cs
        if ($LASTEXITCODE) { throw 'Could not build the optional animation exporter.' }
    }
    if ($Verify -or $DesktopTest) {
        & $compiler @common /target:exe /main:Lulu.Verification /out:build\Verify.exe @sources Tests\Verification.cs Tests\ReminderTests.cs Tests\ExpressionTests.cs Tests\PanelTests.cs Tests\VisitTests.cs Tests\CompanionTests.cs Tests\StudioTests.cs Tests\PlayTests.cs
        if ($LASTEXITCODE) { throw 'Could not build tests.' }
        & .\build\Verify.exe
        if ($LASTEXITCODE) { throw 'Verification failed.' }
        if ($DesktopTest) {
            foreach ($suite in 'desktop', 'wardrobe-desktop', 'studio-desktop') {
                & .\build\Verify.exe $suite
                if ($LASTEXITCODE) { throw "Desktop test failed ($suite)." }
            }
        }
    }
    & $compiler @common /target:winexe /win32icon:build\Lulu.ico /out:build\Lulu.exe @sources
    if ($LASTEXITCODE) { throw 'Could not build the desktop pet.' }
    if ($Package -or $InstallerTest) {
        & .\build\Preview.exe setup
        if ($LASTEXITCODE) { throw 'Could not render the installer artwork.' }
        if ($InstallerTest) {
            & $compiler @common /target:winexe /out:build\SetupProbe.exe Desktop\Options.cs Desktop\SkinDesign.cs Tests\SetupProbe.cs
            if ($LASTEXITCODE) { throw 'Could not build the installer launch probe.' }
            & $compiler @common /target:exe /out:build\InstallerTests.exe Tests\InstallerTests.cs
            if ($LASTEXITCODE) { throw 'Could not build installer tests.' }
        }
        & .\Installer\Package.ps1 -MakeNSIS $MakeNSIS -InstallerTest:$InstallerTest
        if ($LASTEXITCODE) { throw 'Could not build the installer.' }
    }
    if ($StageOnly -or $Package -or $InstallerTest) {
        Get-Item -LiteralPath build\Lulu.exe | Select-Object FullName,Length
    } else {
        Copy-Item -LiteralPath build\Lulu.exe -Destination Lulu.exe -Force
        Get-Item -LiteralPath Lulu.exe | Select-Object FullName,Length
    }
}
finally { Pop-Location }
