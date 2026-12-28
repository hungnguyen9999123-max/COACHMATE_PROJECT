$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\src\CoachMate.API\CoachMate.API.csproj'))
[string]$dbUser = Read-Host 'MySQL username (same as DBeaver)'
$dbUser = $dbUser.Trim()
if ([string]::IsNullOrWhiteSpace($dbUser)) { throw 'Username is required.' }
$dbPassword = Read-Host 'MySQL password (hidden)' -AsSecureString
$passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($dbPassword)
$previousOutputEncoding = $OutputEncoding
try {
    $connectionBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $connectionBuilder['Server'] = '127.0.0.1'
    $connectionBuilder['Port'] = '3306'
    $connectionBuilder['Database'] = 'coachmate_dev'
    # PowerShell 5.1 can wrap Read-Host output in PSObject. The indexer needs
    # an explicit string conversion rather than a wrapped object value.
    $connectionBuilder['User ID'] = [string]$dbUser
    $connectionBuilder['Password'] = [string][Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
    $payload = @{ 'ConnectionStrings:CoachMateDb' = $connectionBuilder.ConnectionString } | ConvertTo-Json -Compress
    # Windows PowerShell otherwise uses ASCII for native standard input.
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $payload | & dotnet user-secrets set --project $projectPath
    if ($LASTEXITCODE -ne 0) { throw 'Could not save User Secrets.' }
    Write-Host 'Saved ConnectionStrings:CoachMateDb in your local User Secrets.'
} finally {
    $OutputEncoding = $previousOutputEncoding
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
    $payload = $null
    $connectionBuilder = $null
    $dbPassword.Dispose()
}
