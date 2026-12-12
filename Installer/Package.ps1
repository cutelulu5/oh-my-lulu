[CmdletBinding()]
param([string]$MakeNSIS, [switch]$InstallerTest)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    if (-not $MakeNSIS) {
        $MakeNSIS = (Get-Command makensis.exe -CommandType Application -ErrorAction SilentlyContinue |
            Select-Object -First 1).Source
        if (-not $MakeNSIS) {
            foreach ($base in @($env:NSISDIR, "${env:ProgramFiles(x86)}\NSIS", "$env:ProgramFiles\NSIS", '.\build\nsis-3.13\Bin')) {
                if ($base -and (Test-Path -LiteralPath "$base\makensis.exe" -PathType Leaf)) {
                    $MakeNSIS = "$base\makensis.exe"
                    break
                }
            }
        }
    }
    if (-not $MakeNSIS) { throw 'Install NSIS 3.13 or pass -MakeNSIS with the path to makensis.exe.' }
    $MakeNSIS = (Resolve-Path -LiteralPath $MakeNSIS).Path
    $version = [version](Get-Item -LiteralPath build\Lulu.exe).VersionInfo.FileVersion
    New-Item -ItemType Directory -Path dist -Force | Out-Null
    & $MakeNSIS /V2 /WX /INPUTCHARSET UTF8 "/DAPP_VERSION=$($version.ToString(3))" "/DAPP_FILE_VERSION=$version" Installer\OhMyLulu.nsi
    if ($LASTEXITCODE) { throw 'NSIS compilation failed.' }

    $package = Get-Item -LiteralPath dist\OhMyLulu-Setup.exe
    $hash = (Get-FileHash -LiteralPath $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$($package.FullName).sha256" -Value "$hash  $($package.Name)" -Encoding Ascii
    $package | Select-Object FullName, Length, @{Name='SHA256';Expression={$hash}}
    if ($InstallerTest) {
        & .\build\InstallerTests.exe $MakeNSIS
        if ($LASTEXITCODE) { throw 'Installer tests failed.' }
    }
}
finally { Pop-Location }
