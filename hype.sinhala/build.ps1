[CmdletBinding()]
param(
    [switch]$Screenshots
)

# All inputs and outputs stay in this tree. No package manager or network calls.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework compiler was not found. Build on Windows with .NET Framework 4.8.'
}

function Invoke-CSharpBuild([string[]]$Flags) {
    & $compiler @Flags
    if ($LASTEXITCODE -ne 0) { throw "C# build failed with exit code $LASTEXITCODE" }
}

Push-Location -LiteralPath $PSScriptRoot
try {
    foreach ($name in 'build','dist') {
        [void][System.IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $name))
    }
    $core = @('/nologo','/codepage:65001','/optimize+','/warnaserror+','src\Legacy.cs','src\Singlish.cs')
    $app = @("/lib:$framework\WPF",'@tools\application.rsp')
    Invoke-CSharpBuild -Flags (@('/target:exe','/out:build\ConverterTests.exe','tests\ConverterTests.cs') + $core)
    & .\build\ConverterTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Conversion checks failed.' }

    Invoke-CSharpBuild -Flags (@('/target:exe','/out:build\UiTests.exe','/main:Hype.Sinhala.UiTests','tests\UiTests.cs','tests\ConverterTests.cs') + $app)
    if ($Screenshots) { & .\build\UiTests.exe 'build\previews' }
    else { & .\build\UiTests.exe }
    if ($LASTEXITCODE -ne 0) { throw 'User interface checks failed.' }

    & .\build.cmd
    if ($LASTEXITCODE -ne 0) { throw 'Windows application build failed.' }
    $version = [version](Get-Item -LiteralPath '.\build\hype.sinhala.exe').VersionInfo.FileVersion
    $package = "hype.sinhala-v$($version.ToString(3))-Windows.zip"
    $zip = Join-Path $PSScriptRoot "dist\$package"
    $files = @('.\build\hype.sinhala.exe', '.\docs\QUICKSTART.txt')
    if (Test-Path -LiteralPath '.\LICENSE') { $files += '.\LICENSE' }
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'dist\SHA256SUMS.txt'), "$hash  $package" + [Environment]::NewLine, [Text.Encoding]::ASCII)
    Write-Host "Ready: dist\$package"
    Write-Host "SHA256: $hash"
}
finally { Pop-Location }
