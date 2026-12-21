param(
    [ValidateSet('build','ports','upload','monitor','configure')]
    [string]$Action = 'build',
    [ValidatePattern('^COM[0-9]+$')][string]$Port
)
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot
$workspace=Split-Path $project
$pio=Join-Path $workspace 'pio-env\Scripts\pio.exe'
if (Test-Path $pio) {
    $env:PLATFORMIO_CORE_DIR=Join-Path $workspace 'pio-core'
} else { $pio='pio' }
if ($Action -eq 'configure') {
    $target=Join-Path $PSScriptRoot 'AgriSense\secrets.h'
    $existing=Test-Path $target
    $ssid=Read-Host '2.4 GHz WiFi name'
    $wifi=[Net.NetworkCredential]::new('',(Read-Host 'WiFi password' -AsSecureString)).Password
    if(!$ssid){throw 'Missing WiFi name'}
    $values=@{WIFI_SSID=$ssid;WIFI_PASSWORD=$wifi}
    if($existing){
        $lines=Get-Content -Encoding UTF8 $target
    }else{
        $values.INFLUXDB_ORG=Read-Host 'InfluxDB organization ID'
        $values.INFLUXDB_TOKEN=[Net.NetworkCredential]::new('',(Read-Host 'AI bucket write-only token' -AsSecureString)).Password.Trim()
        if(!$values.INFLUXDB_ORG -or !$values.INFLUXDB_TOKEN){throw 'Missing settings'}
        $lines=Get-Content (Join-Path $PSScriptRoot 'AgriSense\secrets.example.h')
    }
    $output=foreach($line in $lines){
        if($line -match '^#define (\w+) ' -and $values.ContainsKey($Matches[1])){
            $key=$Matches[1]
            $value=$values[$key].Replace('\','\\').Replace('"','\"')
            '#define '+$key+' "'+$value+'"'
        }else{$line}
    }
    [IO.File]::WriteAllLines($target,[string[]]$output,[Text.UTF8Encoding]::new($false))
    Write-Host 'Local settings saved. Build and upload again.'
    return
}
Push-Location $project
try{
    if($Action -in 'upload','monitor' -and !$Port){throw 'Provide -Port COMx'}
    switch($Action){
        'build' { & $pio run -j 6 }
        'ports' { & $pio device list }
        'upload' { & $pio run -j 6 -t upload --upload-port $Port }
        'monitor' { & $pio device monitor -p $Port -b 115200 --eol LF }
    }
    if($LASTEXITCODE){throw 'PlatformIO command failed'}
}finally{Pop-Location}
