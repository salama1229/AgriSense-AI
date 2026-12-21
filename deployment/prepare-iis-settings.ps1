param([Parameter(Mandatory)][string]$Template)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Security
[xml]$xml=Get-Content -LiteralPath $Template -Raw
$vars=$xml.SelectSingleNode('/configuration/location/system.webServer/aspNetCore/environmentVariables')
if($vars.ChildNodes.Count -ne 1 -or $vars.FirstChild.GetAttribute('name') -ne 'AGRISENSE_HOSTED'){throw 'Unexpected IIS template'}
$settings=@{
    AGRISENSE_GMAIL=[Environment]::GetEnvironmentVariable('AGRISENSE_GMAIL','User')
    INFLUXDB_READ_TOKEN=[Environment]::GetEnvironmentVariable('INFLUXDB_READ_TOKEN','User')
    AGRISENSE_GMAIL_APP_PASSWORD=[Text.Encoding]::UTF8.GetString([Security.Cryptography.ProtectedData]::Unprotect([Convert]::FromBase64String([Environment]::GetEnvironmentVariable('AGRISENSE_GMAIL_PROTECTED','User')),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser))
}
foreach($entry in $settings.GetEnumerator()){
    if([string]::IsNullOrWhiteSpace($entry.Value)){throw 'Missing setting'}
    $node=$xml.CreateElement('environmentVariable')
    $node.SetAttribute('name',$entry.Key)
    $node.SetAttribute('value',$entry.Value)
    [void]$vars.AppendChild($node)
}
$stage=New-Item -ItemType Directory -Path (Join-Path $env:LOCALAPPDATA ('AgriSense-IIS-'+[guid]::NewGuid().ToString('N')))
$acl=Get-Acl $stage.FullName
$acl.SetAccessRuleProtection($true,$false)
$acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new([Security.Principal.WindowsIdentity]::GetCurrent().User,'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
Set-Acl $stage.FullName $acl
$xml.Save((Join-Path $stage.FullName 'web.config'))
$stage.FullName
