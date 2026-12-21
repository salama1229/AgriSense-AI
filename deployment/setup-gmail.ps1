$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$senderAddress = (Read-Host 'Gmail sender address').Trim()
if ($senderAddress -notmatch '^[a-zA-Z0-9._+-]+@gmail\.com$') { throw 'Invalid Gmail address' }
$secret = Read-Host 'Google App Password (16 characters)' -AsSecureString
$plain = [System.Net.NetworkCredential]::new('', $secret).Password.Replace(' ','')
if ($plain.Length -ne 16) { throw 'Expected a 16-character Google App Password' }
$encrypted = [Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes($plain), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
[Environment]::SetEnvironmentVariable('AGRISENSE_GMAIL_PROTECTED',[Convert]::ToBase64String($encrypted),'User')
[Environment]::SetEnvironmentVariable('AGRISENSE_GMAIL',$senderAddress,'User')
Remove-Variable plain,secret
Write-Host 'Saved for this Windows user. Open https://localhost:7217/login'
