$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$whisperDir = Join-Path $scriptDir "whisper"
New-Item -ItemType Directory -Force -Path $whisperDir | Out-Null

$zipPath = Join-Path $whisperDir "whisper-bin-x64.zip"
$modelPath = Join-Path $whisperDir "ggml-small-q5_1.bin"
$cliPath = Join-Path $whisperDir "Release\whisper-cli.exe"

if (-not (Test-Path $cliPath)) {
    Write-Host "Downloading whisper.cpp Windows x64 binaries (b5907)..."
    curl.exe -L --fail --progress-bar "https://github.com/ggml-org/whisper.cpp/releases/download/b5907/whisper-bin-x64.zip" -o $zipPath
    Expand-Archive -Path $zipPath -DestinationPath $whisperDir -Force
    Remove-Item $zipPath -Force
}

if (-not (Test-Path $modelPath)) {
    Write-Host "Downloading multilingual Whisper model ggml-small-q5_1.bin (~181 MB)..."
    curl.exe -L --fail --progress-bar "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin" -o $modelPath
}

Write-Host "Local Whisper setup complete! You can now run HanaLanguageTutor.exe."
