$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms,System.Drawing,System.Security
$dialog = New-Object Windows.Forms.Form
$dialog.Text = 'AgriSense Gmail Setup'
$dialog.ClientSize = [Drawing.Size]::new(440,245)
$dialog.StartPosition = 'CenterScreen'
$dialog.Font = [Drawing.Font]::new('Segoe UI',11)
$dialog.TopMost = $true
function New-SetupControl($kind,$caption,$y) {
    $control = New-Object "Windows.Forms.$kind"
    $control.SetBounds(20,$y,400,32)
    $control.Text = $caption
    $dialog.Controls.Add($control)
    return $control
}
$label = New-SetupControl Label 'Gmail address' 15
$address = New-SetupControl TextBox '' 48
$label = New-SetupControl Label 'Google App Password (16 characters)' 90
$passwordBox = New-SetupControl TextBox '' 122
$passwordBox.UseSystemPasswordChar = $true
$save = New-SetupControl Button 'Save for this Windows user' 181
$dialog.AcceptButton = $save
$save.Add_Click({
    $senderAddress = $address.Text.Trim()
    $secretText = $passwordBox.Text.Replace(' ','')
    if ($senderAddress -notmatch '^[a-zA-Z0-9._+-]+@gmail\.com$' -or $secretText.Length -ne 16) {
        [void][Windows.Forms.MessageBox]::Show($dialog,'Check the Gmail address and 16-character App Password.')
        return
    }
    $encrypted = [Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes($secretText),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
    [Environment]::SetEnvironmentVariable('AGRISENSE_GMAIL_PROTECTED',[Convert]::ToBase64String($encrypted),'User')
    [Environment]::SetEnvironmentVariable('AGRISENSE_GMAIL',$senderAddress,'User')
    $passwordBox.Clear()
    $dialog.Close()
})
$dialog.Add_Shown({$dialog.Activate()})
[void]$dialog.ShowDialog()
$dialog.Dispose()
