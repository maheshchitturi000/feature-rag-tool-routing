# Runs Qdrant on this machine without Docker. It keeps running after this window closes; run the script
# again after restarting Windows. Data is kept in %LOCALAPPDATA%\IntelligentDocumentQA\qdrant.
# To stop it: Get-Process qdrant* | Stop-Process
$ErrorActionPreference = 'Stop'
$version = '1.21.0'
$sha256 = '204f52da70a6dc6b2efb8e28566a622c5cc5dad8b869578543d6c03c3677446a'
$url = 'http://127.0.0.1:6333'
$folder = Join-Path $env:LOCALAPPDATA 'IntelligentDocumentQA\qdrant'
$program = Join-Path $folder "qdrant-$version.exe"

function Get-QdrantVersion {
    try { return (Invoke-RestMethod $url -TimeoutSec 2).version } catch { return $null }
}

$running = Get-QdrantVersion
if ($running) {
    Write-Host "Qdrant $running is already running at $url"
    exit 0
}

if (-not (Test-Path $program)) {
    New-Item -ItemType Directory -Force $folder | Out-Null
    $zip = Join-Path $folder 'download.zip'
    Write-Host "Downloading Qdrant $version..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest "https://github.com/qdrant/qdrant/releases/download/v$version/qdrant-x86_64-pc-windows-msvc.zip" -OutFile $zip -UseBasicParsing
    if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $sha256) {
        Remove-Item $zip
        throw 'The downloaded file does not match the expected checksum.'
    }
    Expand-Archive $zip $folder -Force
    Move-Item (Join-Path $folder 'qdrant.exe') $program -Force
    Remove-Item $zip
}

# No API key is set, so only this machine may connect.
$env:QDRANT__SERVICE__HOST = '127.0.0.1'
$env:QDRANT__TELEMETRY_DISABLED = 'true'
$process = Start-Process $program -WorkingDirectory $folder -WindowStyle Hidden -PassThru

foreach ($attempt in 1..30) {
    if (Get-QdrantVersion) {
        Write-Host "Qdrant $version is running at $url (process $($process.Id))"
        exit 0
    }
    if ($process.HasExited) { throw "Qdrant stopped with exit code $($process.ExitCode)." }
    Start-Sleep -Milliseconds 500
}
throw 'Qdrant did not answer within 15 seconds.'
