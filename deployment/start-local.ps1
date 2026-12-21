param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$web = Join-Path $PSScriptRoot '..\backend\AgriSense.Web'
$url = 'https://localhost:7217'
function Test-AgriSenseSite {
    try {
        $page = Invoke-WebRequest "$url/account/login" -UseBasicParsing -TimeoutSec 3
        return $page.StatusCode -eq 200 -and $page.Content.Contains('AgriSense AI')
    } catch { return $false }
}
$ports = [System.IO.Ports.SerialPort]::GetPortNames()
if ($ports.Count) { Write-Host "Serial ports: $($ports -join ', ')" }
else { Write-Host 'No serial port detected. Check the USB data cable and board.' }
if (-not (Test-AgriSenseSite)) {
    if ($CheckOnly) { throw 'AgriSense is not responding on HTTPS.' }
    dotnet build $web -c Release
    if ($LASTEXITCODE) { throw 'Website build failed.' }
    $server = Start-Process -FilePath dotnet -WorkingDirectory $web -WindowStyle Hidden -PassThru -ArgumentList 'bin/Release/net10.0/AgriSense.Web.dll --urls "https://localhost:7217;http://127.0.0.1:5167"'
    for ($i=0; $i -lt 15; $i++) {
        if ($server.HasExited) { throw 'Server stopped. Check HTTPS certificate and ports.' }
        if (Test-AgriSenseSite) { break }
        Start-Sleep -Milliseconds 500
    }
    if (-not (Test-AgriSenseSite)) { throw 'Local website did not respond.' }
}
Write-Host "AgriSense ready: $url"
if (-not $CheckOnly) { Start-Process $url }
