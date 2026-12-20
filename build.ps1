$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path $scriptDir "HanaLanguageTutor.exe"
$daylightRes = Join-Path $scriptDir "assets\hana_daylight.png"
$avatarRes = Join-Path $scriptDir "assets\hana_avatar.png"

$sources = @(
    (Join-Path $scriptDir "Program.cs"),
    (Join-Path $scriptDir "Models.cs"),
    (Join-Path $scriptDir "WaveRecorder.cs"),
    (Join-Path $scriptDir "SpeechService.cs"),
    (Join-Path $scriptDir "GrammarCoach.cs"),
    (Join-Path $scriptDir "KansaiCoach.cs"),
    (Join-Path $scriptDir "AiClient.cs"),
    (Join-Path $scriptDir "DialControls.cs"),
    (Join-Path $scriptDir "MainForm.cs")
)

$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$presCore = Join-Path $wpfDir "PresentationCore.dll"
$winBase = Join-Path $wpfDir "WindowsBase.dll"

$argsList = @(
    "/nologo",
    "/codepage:65001",
    "/utf8output",
    "/target:winexe",
    "/optimize+",
    "/out:$outExe",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Web.Extensions.dll",
    "/reference:$presCore",
    "/reference:$winBase"
)

if (Test-Path $daylightRes) {
    $argsList += "/resource:$daylightRes,hana_daylight.png"
}
if (Test-Path $avatarRes) {
    $argsList += "/resource:$avatarRes,hana_avatar.png"
}

$argsList += $sources

Write-Host "Compiling HanaLanguageTutor.exe with Dial House UI..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$sizeKB = [Math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Build succeeded: $outExe ($sizeKB KB)"
