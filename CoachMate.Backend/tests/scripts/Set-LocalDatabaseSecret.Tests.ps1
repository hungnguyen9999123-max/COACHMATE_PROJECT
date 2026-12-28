# Run with powershell.exe (5.1) or pwsh. All input and dotnet calls are mocked;
# this regression check never reads or writes real User Secrets.
$ErrorActionPreference = 'Stop'
$global:CoachMateSecretTest_SaveCalls = 0
$global:CoachMateSecretTest_Password = 'sample;"=' + [char]0x1EAD + [char]0x03A9
$originalEncoding = $OutputEncoding

function Read-Host {
    param([string]$Prompt, [switch]$AsSecureString)
    if ($AsSecureString) {
        return (ConvertTo-SecureString $global:CoachMateSecretTest_Password -AsPlainText -Force)
    }
    # Pipeline output reproduces Windows PowerShell's wrapped string behavior.
    Write-Output ' root '
}

function dotnet {
    if (($args -join ' ') -notmatch '^user-secrets set --project ') {
        throw 'Unexpected dotnet invocation.'
    }
    $receivedJson = @($input) -join [Environment]::NewLine
    $settings = $receivedJson | ConvertFrom-Json
    $builder = New-Object System.Data.Common.DbConnectionStringBuilder
    $builder.set_ConnectionString([string]$settings.'ConnectionStrings:CoachMateDb')
    if ($builder.get_Item('User ID') -ne 'root') { throw 'Username was not serialized correctly.' }
    if ($builder.get_Item('Password') -cne $global:CoachMateSecretTest_Password) { throw 'Password escaping failed.' }
    if ($builder.get_Item('Database') -ne 'coachmate_dev') { throw 'Wrong database.' }
    if ($OutputEncoding.CodePage -ne 65001) { throw 'Native stdin must use UTF-8.' }
    $global:CoachMateSecretTest_SaveCalls++
    $global:LASTEXITCODE = 0
}

& (Join-Path $PSScriptRoot '..\..\tools\Set-LocalDatabaseSecret.ps1')
if ($global:CoachMateSecretTest_SaveCalls -ne 1) { throw 'Secret setter was not called exactly once.' }
if ($OutputEncoding -ne $originalEncoding) { throw 'OutputEncoding was not restored.' }
Write-Output ('PASS secret setup regression on PowerShell ' + $PSVersionTable.PSVersion)



