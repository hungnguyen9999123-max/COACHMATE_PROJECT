$ErrorActionPreference = 'Stop'
$schemaPath = Join-Path $PSScriptRoot '..\..\docs\backend-architecture\mysql_schema_audit.csv'
$entitiesPath = Join-Path $PSScriptRoot '..\src\CoachMate.Infrastructure\Persistence\SchemaEntities.cs'
$modelPath = Join-Path $PSScriptRoot '..\src\CoachMate.Infrastructure\Persistence\CoachMateDatabaseModel.cs'
$tables = Import-Csv -LiteralPath $schemaPath
$entityNames = @{
    audit_logs='AuditLog'; cancellation_policies='CancellationPolicy'; coach_applications='CoachApplication';
    coach_pro_subscriptions='CoachProSubscription'; coach_profiles='CoachProfile'; commission_rules='CommissionRule';
    course_enrollments='CourseEnrollment'; course_reviews='CourseReview'; course_sessions='CourseSession';
    courses='Course'; courts='Court'; financial_transactions='FinancialTransaction'; idempotency_records='IdempotencyRecord';
    match_sets='MatchSet'; matches='Match'; notifications='Notification'; organizer_profiles='OrganizerProfile';
    outbox_messages='OutboxMessage'; payment_transactions='PaymentTransaction'; payment_webhook_events='PaymentWebhookEvent';
    payouts='Payout'; referees='Referee'; refresh_sessions='RefreshSession'; refunds='Refund'; scoring_rules='ScoringRule';
    student_profiles='StudentProfile'; system_settings='SystemSetting'; tournament_categories='TournamentCategory';
    tournament_registration_members='TournamentRegistrationMember'; tournament_registrations='TournamentRegistration';
    tournaments='Tournament'; users='User'
}
function Convert-PropertyName([string]$name) {
    return (($name -split '_') | ForEach-Object { if ($_.Length) { $_.Substring(0,1).ToUpperInvariant() + $_.Substring(1) } }) -join ''
}
function Get-ColumnInfo([string]$definition) {
    if ($definition -notmatch '^([A-Za-z0-9_]+) (.+?) (NOT NULL|NULL)(.*)$') { throw "Cannot parse column definition: $definition" }
    return [PSCustomObject]@{ Name=$Matches[1]; Type=$Matches[2]; Required=($Matches[3] -eq 'NOT NULL'); Extra=$Matches[4] }
}
function Get-CSharpType($column) {
    $type = $column.Type.ToLowerInvariant()
    if ($type -like 'char(36)') { $baseType='Guid' }
    elseif ($type -like 'binary(*)' -or $type -eq 'blob' -or $type -like 'varbinary(*)') { $baseType='byte[]' }
    elseif ($type -eq 'json' -or $type -like 'varchar(*)' -or $type -like 'char(*)' -or $type -eq 'text' -or $type -eq 'mediumtext' -or $type -eq 'longtext') { $baseType='string' }
    elseif ($type -like 'datetime*' -or $type -eq 'timestamp') { $baseType='DateTime' }
    elseif ($type -eq 'date') { $baseType='DateOnly' }
    elseif ($type -eq 'bigint') { $baseType='long' }
    elseif ($type -eq 'smallint') { $baseType='short' }
    elseif ($type -eq 'tinyint(1)') { $baseType='bool' }
    elseif ($type -eq 'int' -or $type -eq 'integer') { $baseType='int' }
    elseif ($type -like 'decimal(*)' -or $type -like 'numeric(*)') { $baseType='decimal' }
    else { throw "Unsupported MySQL type '$($column.Type)' for $($column.Name)" }
    if (-not $column.Required) { return "${baseType}?" }
    return $baseType
}
$entitySource = [System.Text.StringBuilder]::new()
[void]$entitySource.AppendLine('namespace CoachMate.Infrastructure.Persistence;')
[void]$entitySource.AppendLine()
foreach ($table in $tables) {
    $entityName = $entityNames[$table.TABLE_NAME]
    [void]$entitySource.AppendLine("public sealed class $entityName")
    [void]$entitySource.AppendLine('{')
    foreach ($item in ($table.columns_definition -split '; ')) {
        $column = Get-ColumnInfo $item
        $type = Get-CSharpType $column
        $initializer = if ($type -eq 'string') { ' = string.Empty;' } elseif ($type -eq 'byte[]') { ' = Array.Empty<byte>();' } else { '' }
        [void]$entitySource.AppendLine("    public $type $(Convert-PropertyName $column.Name) { get; set; }$initializer")
    }
    [void]$entitySource.AppendLine('}')
    [void]$entitySource.AppendLine()
}
Set-Content -LiteralPath $entitiesPath -Value $entitySource.ToString() -Encoding utf8

$model = [System.Text.StringBuilder]::new()
[void]$model.AppendLine('using Microsoft.EntityFrameworkCore;')
[void]$model.AppendLine('using Microsoft.EntityFrameworkCore.Metadata.Builders;')
[void]$model.AppendLine()
[void]$model.AppendLine('namespace CoachMate.Infrastructure.Persistence;')
[void]$model.AppendLine()
[void]$model.AppendLine('internal static class CoachMateDatabaseModel')
[void]$model.AppendLine('{')
[void]$model.AppendLine('    public static void Configure(ModelBuilder modelBuilder)')
[void]$model.AppendLine('    {')
foreach ($table in $tables) {
    $entityName = $entityNames[$table.TABLE_NAME]
    $columns = @($table.columns_definition -split '; ' | ForEach-Object { Get-ColumnInfo $_ })
    $builderName = "entity_$($table.TABLE_NAME)"
    [void]$model.AppendLine("        var $builderName = modelBuilder.Entity<$entityName>();")
    [void]$model.AppendLine("        $builderName.ToTable(`"$($table.TABLE_NAME)`");")
    $primaryKeys = @($columns | Where-Object { $_.Extra -match '\bPRI\b' } | ForEach-Object { Convert-PropertyName $_.Name })
    if ($primaryKeys.Count -eq 0) { throw "No primary key metadata for $($table.TABLE_NAME)" }
    $pkLiteral = ($primaryKeys | ForEach-Object { "`"$_`"" }) -join ', '
    [void]$model.AppendLine("        $builderName.HasKey(new[] { $pkLiteral }).HasName(`"PRIMARY`");")
    foreach ($column in $columns) {
        $property = Convert-PropertyName $column.Name
        $requiredCall = if ($column.Required) { '.IsRequired()' } else { '.IsRequired(false)' }
        $builderCall = "        $builderName.Property(e => e.$property).HasColumnName(`"$($column.Name)`").HasColumnType(`"$($column.Type)`")$requiredCall"
        if ($column.Extra -match 'GENERATED') { $builderCall += '.ValueGeneratedOnAddOrUpdate()' }
        if ($column.Extra -match "DEFAULT '([^']*)'") {
            $defaultValue = $Matches[1]
            $type = Get-CSharpType $column
            if ($type -eq 'string') { $builderCall += ".HasDefaultValue(`"$defaultValue`")" }
            elseif ($type -eq 'bool') { $builderCall += ('.HasDefaultValue(' + ($(if ($defaultValue -eq '0') {'false'} else {'true'})) + ')') }
            else { $builderCall += ".HasDefaultValue($defaultValue)" }
        }
        [void]$model.AppendLine($builderCall + ';')
    }
    $indexes = @{}
    foreach ($index in ($table.indexes_list -split '; ')) {
        if ($index -match '^PRIMARY\(') { continue }
        if ($index -notmatch '^(.+?)\(([^()]*)\)( UNIQUE)?$') { continue }
        $indexName = $Matches[1]
        $columnName = $Matches[2]
        $unique = [bool]$Matches[3]
        if (-not $indexes.ContainsKey($indexName)) { $indexes[$indexName] = [PSCustomObject]@{ Columns=[System.Collections.Generic.List[string]]::new(); Unique=$unique } }
        $indexes[$indexName].Columns.Add((Convert-PropertyName $columnName))
        $indexes[$indexName].Unique = $indexes[$indexName].Unique -or $unique
    }
    foreach ($indexName in ($indexes.Keys | Sort-Object)) {
        $index = $indexes[$indexName]
        $props = ($index.Columns | ForEach-Object { "`"$_`"" }) -join ', '
        $uniqueCall = if ($index.Unique) { '.IsUnique()' } else { '' }
        [void]$model.AppendLine("        $builderName.HasIndex(new[] { $props }, `"$indexName`")$uniqueCall;")
    }
    $fkNames = @([regex]::Matches($table.constraints_list, 'FOREIGN KEY:([^;]+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
    $fkPairs = @($table.foreign_keys -split '; ' | Where-Object { $_ })
    if ($table.TABLE_NAME -in @('matches', 'scoring_rules')) {
        $composite = @($fkPairs | Where-Object { $_ -like 'category_id -> *' -or $_ -like 'tournament_id -> *' })
        $remaining = @($fkPairs | Where-Object { $_ -notlike 'category_id -> *' -and $_ -notlike 'tournament_id -> *' })
        $fkPairs = @($composite -join ', ') + $remaining
    }
    if ($table.TABLE_NAME -eq 'tournament_registration_members') {
        $composite = @($fkPairs | Where-Object { $_ -like 'registration_id -> *' -or ($_ -like 'category_id -> tournament_registrations.*') })
        $remaining = @($fkPairs | Where-Object { $_ -notlike 'registration_id -> *' -and $_ -notlike 'category_id -> tournament_registrations.*' })
        $fkPairs = @($composite -join ', ') + $remaining
        $fkNames = @('fk_tournament_members_registration', 'fk_tournament_members_category', 'fk_tournament_members_user')
    }
    if ($fkNames.Count -ne $fkPairs.Count) { throw "Foreign key metadata count mismatch for $($table.TABLE_NAME): $($fkNames.Count) names, $($fkPairs.Count) links" }
    for ($i=0; $i -lt $fkNames.Count; $i++) {
        $pairs = @($fkPairs[$i] -split ', ')
        $sourceProps = [System.Collections.Generic.List[string]]::new()
        $targetProps = [System.Collections.Generic.List[string]]::new()
        $targetTable = $null
        foreach ($pair in $pairs) {
            if ($pair -notmatch '^([a-z0-9_]+) -> ([a-z0-9_]+)\.([a-z0-9_]+)$') { throw "Cannot parse FK $pair on $($table.TABLE_NAME)" }
            $sourceProps.Add((Convert-PropertyName $Matches[1]))
            $targetTable = $Matches[2]
            $targetProps.Add((Convert-PropertyName $Matches[3]))
        }
        if (-not $entityNames.ContainsKey($targetTable)) { throw "Unknown FK target table $targetTable" }
        $sourceLiteral = ($sourceProps | ForEach-Object { "`"$_`"" }) -join ', '
        $targetLiteral = ($targetProps | ForEach-Object { "`"$_`"" }) -join ', '
        $targetEntity = $entityNames[$targetTable]
        [void]$model.AppendLine("        $builderName.HasOne<$targetEntity>().WithMany().HasForeignKey(new[] { $sourceLiteral }).HasPrincipalKey(new[] { $targetLiteral }).HasConstraintName(`"$($fkNames[$i])`").OnDelete(DeleteBehavior.Restrict);")
    }
    [void]$model.AppendLine()
}
[void]$model.AppendLine('    }')
[void]$model.AppendLine('}')
Set-Content -LiteralPath $modelPath -Value $model.ToString() -Encoding utf8
Write-Output "Generated $($tables.Count) entities and mappings from the read-only schema inventory."

