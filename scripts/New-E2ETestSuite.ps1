<#
.SYNOPSIS
    Scaffolds live E2E test suites, ExpectedData classes, and per-dialect SQL scripts from SqlInterpol.Testing.Specifications.

.EXAMPLE
    pwsh ./scripts/New-E2ETestSuite.ps1 -List

.EXAMPLE
    pwsh ./scripts/New-E2ETestSuite.ps1 -Suite Select

.EXAMPLE
    pwsh ./scripts/New-E2ETestSuite.ps1 -Suite WhereAs -SeedLayout PerTest

.EXAMPLE
    pwsh ./scripts/New-E2ETestSuite.ps1 -Suite Update -IncludeVerify -DefaultMode Skip
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string[]]$Suite,

    [ValidateSet("PostgreSql", "SqlServer", "SqLite", "MySql", "Oracle", "Firebird")]
    [string[]]$Dialect = @("PostgreSql", "SqlServer", "SqLite", "MySql", "Oracle", "Firebird"),

    [ValidateSet("Init", "PerTest", "None")]
    [string]$SeedLayout = "Init",

    [ValidateSet("Active", "Skip")]
    [string]$DefaultMode = "Active",

    [switch]$IncludeVerify,
    [switch]$List,
    [switch]$Force,
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
if (-not (Test-Path -LiteralPath (Join-Path $repoRoot "src/SqlInterpol.Testing.Specifications"))) {
    $repoRoot = (Resolve-Path ".").Path
}

$specsRoot        = Join-Path $repoRoot "src/SqlInterpol.Testing.Specifications/Specifications"
$abstractionsRoot = Join-Path $repoRoot "tests/core/SqlInterpol.Tests.Shared.Abstractions/Dialects"
$e2eProjectRoot   = Join-Path $repoRoot "tests/core/SqlInterpol.E2E.Tests"
$e2eDataRoot      = Join-Path $e2eProjectRoot "Data"
$e2eDialectsRoot  = Join-Path $e2eProjectRoot "Dialects"
$utf8NoBom        = New-Object System.Text.UTF8Encoding($false)

$DialectConfigs = [ordered]@{
    PostgreSql = @{
        Folder          = "PostgreSql"
        Trait           = "PostgreSQL"
        Collection      = "PostgreSQL E2E"
        Fixture         = "PostgreSqlFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.PostgreSql"
        BaseUsing       = "SqlInterpol.Tests.Dialects.PostgreSql"
        OpenQuote       = '"'
        CloseQuote      = '"'
        SupportsSchemas = $true
    }
    SqlServer = @{
        Folder          = "SqlServer"
        Trait           = "SqlServer"
        Collection      = "SqlServer E2E"
        Fixture         = "SqlServerFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.SqlServer"
        BaseUsing       = "SqlInterpol.Tests.Dialects.SqlServer"
        OpenQuote       = '['
        CloseQuote      = ']'
        SupportsSchemas = $true
    }
    SqLite = @{
        Folder          = "SqLite"
        Trait           = "SqLite"
        Collection      = "SQLite E2E"
        Fixture         = "SqLiteFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.SqLite"
        BaseUsing       = "SqlInterpol.Tests.Dialects.SqLite"
        OpenQuote       = '"'
        CloseQuote      = '"'
        SupportsSchemas = $false
    }
    MySql = @{
        Folder          = "MySql"
        Trait           = "MySql"
        Collection      = "MySql E2E"
        Fixture         = "MySqlFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.MySql"
        BaseUsing       = "SqlInterpol.Tests.Dialects.MySql"
        OpenQuote       = '`'
        CloseQuote      = '`'
        SupportsSchemas = $true
    }
    Oracle = @{
        Folder          = "Oracle"
        Trait           = "Oracle"
        Collection      = "Oracle E2E"
        Fixture         = "OracleFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.Oracle"
        BaseUsing       = "SqlInterpol.Tests.Dialects.Oracle"
        OpenQuote       = '"'
        CloseQuote      = '"'
        SupportsSchemas = $true
    }
    Firebird = @{
        Folder          = "Firebird"
        Trait           = "Firebird"
        Collection      = "Firebird E2E"
        Fixture         = "FirebirdFixture"
        Namespace       = "SqlInterpol.E2E.Tests.Dialects.Firebird"
        BaseUsing       = "SqlInterpol.Tests.Dialects.Firebird"
        OpenQuote       = '"'
        CloseQuote      = '"'
        SupportsSchemas = $false
    }
}

function Get-RepoRelativePath([string]$FullPath) {
    $normRoot = $repoRoot.TrimEnd('\', '/')
    $normFull = $FullPath
    if ($normFull.StartsWith($normRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $normFull.Substring($normRoot.Length).TrimStart('\', '/').Replace('\', '/')
    }
    return $normFull.Replace('\', '/')
}

function Write-GeneratedFile([string]$Path, [string]$Content) {
    $rel = Get-RepoRelativePath $Path
    $exists = Test-Path -LiteralPath $Path
    if ($exists -and -not $Force) {
        Write-Host "  [SKIP]   $rel (already exists; pass -Force to overwrite)" -ForegroundColor DarkGray
        return $false
    }
    if ($DryRun) {
        $tag = if ($exists) { "[OVERWRITE-DRY]" } else { "[CREATE-DRY]   " }
        Write-Host "  $tag $rel" -ForegroundColor Cyan
        return $true
    }
    $dir = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $normalized = $Content.Replace("`r`n", "`n").TrimEnd() + "`n"
    [System.IO.File]::WriteAllText($Path, $normalized, $utf8NoBom)
    $action = if ($exists) { "[UPDATE]" } else { "[CREATE]" }
    Write-Host "  $action $rel" -ForegroundColor Green
    return $true
}

function Find-MatchingBrace([string]$Text, [int]$OpenBraceIndex) {
    $depth = 0
    $i = $OpenBraceIndex
    $len = $Text.Length
    while ($i -lt $len) {
        $ch = $Text[$i]
        if ($ch -eq '/' -and ($i + 1) -lt $len -and $Text[$i + 1] -eq '/') {
            $i += 2
            while ($i -lt $len -and $Text[$i] -ne "`n") { $i++ }
            continue
        }
        if ($ch -eq '/' -and ($i + 1) -lt $len -and $Text[$i + 1] -eq '*') {
            $i += 2
            while (($i + 1) -lt $len -and -not ($Text[$i] -eq '*' -and $Text[$i + 1] -eq '/')) { $i++ }
            $i += 2
            continue
        }
        if ($ch -eq '"') {
            $i++
            while ($i -lt $len) {
                if ($Text[$i] -eq '\') { $i += 2; continue }
                if ($Text[$i] -eq '"') { $i++; break }
                $i++
            }
            continue
        }
        if ($ch -eq '''') {
            $i++
            while ($i -lt $len) {
                if ($Text[$i] -eq '\') { $i += 2; continue }
                if ($Text[$i] -eq '''') { $i++; break }
                $i++
            }
            continue
        }
        if ($ch -eq '{') { $depth++ }
        elseif ($ch -eq '}') {
            $depth--
            if ($depth -eq 0) { return $i }
        }
        $i++
    }
    return -1
}

function ConvertTo-ExpectedPropertyName([string]$MethodName, [string]$SuitePrefix, [string]$SuiteFolder) {
    $trimmed = $MethodName
    foreach ($prefix in @("${SuitePrefix}_", "${SuiteFolder}_")) {
        if ($trimmed.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase) -and $trimmed.Length -gt $prefix.Length) {
            $trimmed = $trimmed.Substring($prefix.Length)
            break
        }
    }

    $parts = $trimmed.Split(@('_'), [System.StringSplitOptions]::RemoveEmptyEntries)
    $sb = New-Object System.Text.StringBuilder
    foreach ($part in $parts) {
        if ($part.Length -eq 1) {
            [void]$sb.Append($part.ToUpperInvariant())
        } else {
            [void]$sb.Append($part.Substring(0, 1).ToUpperInvariant() + $part.Substring(1))
        }
    }

    $candidate = $sb.ToString()
    if ([string]::IsNullOrWhiteSpace($candidate)) { $candidate = $MethodName }
    if ($candidate[0] -match '\d') { $candidate = "Case$candidate" }
    return $candidate
}

function Parse-SqlTableAttribute([string]$AttrBlock, [string]$FallbackName) {
    $tableName = $FallbackName
    $schemaName = $null

    $m = [regex]::Match($AttrBlock, '\[SqlTable\s*\(([^\]]*)\)\]')
    if ($m.Success) {
        $argsText = $m.Groups[1].Value
        $schemaMatch = [regex]::Match($argsText, 'Schema\s*=\s*"([^"]+)"')
        if ($schemaMatch.Success) {
            $schemaName = $schemaMatch.Groups[1].Value
        }
        $nameNamedMatch = [regex]::Match($argsText, 'Name\s*=\s*"([^"]+)"')
        if ($nameNamedMatch.Success) {
            $tableName = $nameNamedMatch.Groups[1].Value
        } else {
            $posMatches = [regex]::Matches($argsText, '(?<!=\s*)"([^"]+)"')
            if ($posMatches.Count -ge 1) {
                $tableName = $posMatches[0].Groups[1].Value
            }
            if (-not $schemaName -and $posMatches.Count -ge 2 -and $argsText -notmatch 'Schema\s*=') {
                $schemaName = $posMatches[1].Groups[1].Value
            }
        }
    }

    return @{ TableName = $tableName; SchemaName = $schemaName }
}

function Parse-ModelColumnsFromParameters([string]$ParamListText, [System.Collections.Generic.HashSet[string]]$ComplexModelNames) {
    $cols = @()
    if ([string]::IsNullOrWhiteSpace($ParamListText)) { return $cols }

    $rawParams = $ParamListText.Split(@(','), [System.StringSplitOptions]::RemoveEmptyEntries)
    foreach ($rawP in $rawParams) {
        $p = $rawP.Trim()
        if ($p -match '\[SqlIgnore(?:Member)?\b') { continue }

        $colOverride = $null
        $cm = [regex]::Match($p, '\[SqlColumn\s*\(\s*(?:Name\s*=\s*)?"([^"]+)"')
        if ($cm.Success) { $colOverride = $cm.Groups[1].Value }

        $clean = [regex]::Replace($p, '\[[^\]]*\]', '').Trim()
        $clean = [regex]::Replace($clean, '\s*=\s*[^,]+$', '').Trim()
        $pm = [regex]::Match($clean, '^([A-Za-z0-9_<>\.\[\]\?]+)\s+@?([A-Za-z0-9_]+)$')
        if (-not $pm.Success) { continue }

        $clrType = $pm.Groups[1].Value.Trim()
        $propName = $pm.Groups[2].Value.Trim()
        $baseType = $clrType.TrimEnd('?').Split('.')[-1]

        if ($baseType -ne "string" -and $baseType -ne "String" -and $baseType -ne "byte[]" -and $ComplexModelNames.Contains($baseType)) {
            continue
        }

        $cols += [pscustomobject]@{
            PropertyName = $propName
            ColumnName   = if ($colOverride) { $colOverride } else { $propName }
            ClrType      = $clrType
            IsNullable   = $clrType.EndsWith("?")
        }
    }
    return $cols
}

function Parse-ModelColumnsFromBody([string]$BodyText, [System.Collections.Generic.HashSet[string]]$ComplexModelNames) {
    $cols = @()
    $propPattern = '(?ms)((?:\s*\[[^\]]+\])*)\s*public\s+(?:virtual\s+|required\s+|new\s+)*([A-Za-z0-9_<>\.\[\]\?]+)\s+@?([A-Za-z0-9_]+)\s*\{\s*get\s*;'
    foreach ($m in [regex]::Matches($BodyText, $propPattern)) {
        $attrs = $m.Groups[1].Value
        $clrType = $m.Groups[2].Value.Trim()
        $propName = $m.Groups[3].Value.Trim()

        if ($attrs -match '\[SqlIgnore(?:Member)?\b') { continue }

        $baseType = $clrType.TrimEnd('?').Split('.')[-1]
        if ($baseType -ne "string" -and $baseType -ne "String" -and $baseType -ne "byte[]" -and $ComplexModelNames.Contains($baseType)) {
            continue
        }
        if ($baseType -match '^(?:List|IList|ICollection|IEnumerable|IReadOnlyList|IReadOnlyCollection)<') {
            continue
        }

        $colOverride = $null
        $cm = [regex]::Match($attrs, '\[SqlColumn\s*\(\s*(?:Name\s*=\s*)?"([^"]+)"')
        if ($cm.Success) { $colOverride = $cm.Groups[1].Value }

        $cols += [pscustomobject]@{
            PropertyName = $propName
            ColumnName   = if ($colOverride) { $colOverride } else { $propName }
            ClrType      = $clrType
            IsNullable   = $clrType.EndsWith("?")
        }
    }
    return $cols
}

function Parse-SuiteModels([System.IO.FileInfo[]]$CsFiles, [string]$SuiteClassName, [System.Collections.Generic.HashSet[string]]$ReferencedEntities) {
    $rawModels = @()
    $complexTypeNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $hasNestedModels = $false

    foreach ($file in $CsFiles) {
        $text = [System.IO.File]::ReadAllText($file.FullName).Replace("`r`n", "`n")
        $searchTarget = $text

        $outerMatch = [regex]::Match($text, "partial\s+class\s+$([regex]::Escape($SuiteClassName))\b[^{]*\{")
        if ($outerMatch.Success) {
            $openIdx = $outerMatch.Index + $outerMatch.Length - 1
            $closeIdx = Find-MatchingBrace $text $openIdx
            if ($closeIdx -gt $openIdx) {
                $inner = $text.Substring($openIdx + 1, $closeIdx - $openIdx - 1)
                if ($inner -match '\b(?:class|record)\s+[A-Za-z0-9_]+') {
                    $searchTarget = $inner
                    if ($file.FullName -match '[\\/]Models[\\/]') {
                        $hasNestedModels = $true
                    }
                }
            }
        }

        $typeHeaderPattern = '(?m)((?:^\s*\[[^\]]+\]\s*\n)*)^\s*public\s+(?:sealed\s+|partial\s+)*(class|record)\s+([A-Za-z0-9_]+)\s*(?:\(([^)]*)\))?\s*(?::[^{;]+)?(\{|;)'
        foreach ($tm in [regex]::Matches($searchTarget, $typeHeaderPattern)) {
            $typeName = $tm.Groups[3].Value
            if ($typeName -eq $SuiteClassName -or $typeName.EndsWith("TestSuite")) { continue }

            [void]$complexTypeNames.Add($typeName)
            $attrs = $tm.Groups[1].Value
            $kind = $tm.Groups[2].Value
            $primaryParams = $tm.Groups[4].Value
            $terminator = $tm.Groups[5].Value
            $bodyText = ""

            if ($terminator -eq '{') {
                $braceIdx = $tm.Index + $tm.Length - 1
                $endBrace = Find-MatchingBrace $searchTarget $braceIdx
                if ($endBrace -gt $braceIdx) {
                    $bodyText = $searchTarget.Substring($braceIdx + 1, $endBrace - $braceIdx - 1)
                }
            }

            $tableMeta = Parse-SqlTableAttribute $attrs $typeName
            $rawModels += [pscustomobject]@{
                TypeName      = $typeName
                Kind          = $kind
                TableName     = $tableMeta.TableName
                SchemaName    = $tableMeta.SchemaName
                PrimaryParams = $primaryParams
                BodyText      = $bodyText
                HasSqlTable   = ($attrs -match '\[SqlTable\b')
            }
        }
    }

    $models = @()
    $seenTables = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($rm in $rawModels) {
        if ($ReferencedEntities.Count -gt 0 -and -not $ReferencedEntities.Contains($rm.TypeName)) {
            continue
        }

        $cols = @()
        if (-not [string]::IsNullOrWhiteSpace($rm.PrimaryParams)) {
            $cols += Parse-ModelColumnsFromParameters $rm.PrimaryParams $complexTypeNames
        }
        if (-not [string]::IsNullOrWhiteSpace($rm.BodyText)) {
            $bodyCols = Parse-ModelColumnsFromBody $rm.BodyText $complexTypeNames
            $existingNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
            foreach ($c in $cols) { [void]$existingNames.Add($c.PropertyName) }
            foreach ($bc in $bodyCols) {
                if ($existingNames.Add($bc.PropertyName)) { $cols += $bc }
            }
        }

        if ($cols.Count -eq 0) { continue }

        $tableKey = "$($rm.SchemaName)|$($rm.TableName)"
        if (-not $seenTables.Add($tableKey)) {
            $existingModel = $models | Where-Object { "$($_.SchemaName)|$($_.TableName)" -ieq $tableKey } | Select-Object -First 1
            if ($null -ne $existingModel) {
                $existingColSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
                foreach ($ec in $existingModel.Columns) { [void]$existingColSet.Add($ec.ColumnName) }
                foreach ($nc in $cols) {
                    if ($existingColSet.Add($nc.ColumnName)) {
                        $existingModel.Columns += $nc
                    }
                }
            }
            continue
        }

        $models += [pscustomobject]@{
            TypeName   = $rm.TypeName
            Kind       = $rm.Kind
            TableName  = $rm.TableName
            SchemaName = $rm.SchemaName
            Columns    = $cols
        }
    }

    return [pscustomobject]@{
        Models          = $models
        HasNestedModels = $hasNestedModels
    }
}

function Parse-SpecificationSuite([System.IO.DirectoryInfo]$SuiteDir) {
    $csFiles = @(Get-ChildItem -LiteralPath $SuiteDir.FullName -Recurse -Filter "*.cs" -File | Sort-Object FullName)
    if ($csFiles.Count -eq 0) { return $null }

    $suiteClassName = $null
    $interfaceName = $null

    foreach ($f in $csFiles) {
        $content = [System.IO.File]::ReadAllText($f.FullName)
        $m = [regex]::Match($content, '\[SqlTestSuite\s*\(\s*typeof\s*\(\s*([A-Za-z0-9_]+)\s*\)\s*\)\]\s*(?:public|internal)\s+(?:abstract\s+)?(?:partial\s+)?class\s+([A-Za-z0-9_]+)')
        if ($m.Success) {
            $interfaceName = $m.Groups[1].Value
            $suiteClassName = $m.Groups[2].Value
            break
        }
    }

    if (-not $suiteClassName) { return $null }

    $suitePrefix = if ($suiteClassName.EndsWith("TestSuite")) {
        $suiteClassName.Substring(0, $suiteClassName.Length - "TestSuite".Length)
    } else {
        $SuiteDir.Name
    }

    $tests = @()
    $referencedEntities = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $usedProps = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)

    $testPattern = '\[SqlTest\s*\(\s*(?:nameof\s*\(\s*(?:[A-Za-z0-9_]+\.)?([A-Za-z0-9_]+)\s*\)|"([A-Za-z0-9_]+)")\s*\)\](?:\s*\[[^\]]+\])*\s*public\s+(?:virtual\s+|async\s+)*(?:void|Task)\s+([A-Za-z0-9_]+)\s*\('

    foreach ($f in $csFiles) {
        $content = [System.IO.File]::ReadAllText($f.FullName).Replace("`r`n", "`n")

        foreach ($em in [regex]::Matches($content, '(?<!Subquery)(?<!Cte)\bEntity\s*<\s*([A-Za-z0-9_]+)\s*>')) {
            [void]$referencedEntities.Add($em.Groups[1].Value)
        }

        foreach ($tm in [regex]::Matches($content, $testPattern)) {
            $dataProp = if ($tm.Groups[1].Success -and $tm.Groups[1].Value) { $tm.Groups[1].Value } else { $tm.Groups[2].Value }
            $methodName = $tm.Groups[3].Value

            $basePropName = ConvertTo-ExpectedPropertyName $methodName $suitePrefix $SuiteDir.Name
            $propName = $basePropName
            $suffix = 2
            while (-not $usedProps.Add($propName)) {
                $propName = "${basePropName}${suffix}"
                $suffix++
            }

            $tests += [pscustomobject]@{
                MethodName   = $methodName
                DataProperty = $dataProp
                ExpectedProp = $propName
            }
        }
    }

    $modelInfo = Parse-SuiteModels $csFiles $suiteClassName $referencedEntities
    $isDmlSuite = $SuiteDir.Name -match '^(?:Insert|Update|Delete|Upsert)'

    return [pscustomobject]@{
        SuiteFolder     = $SuiteDir.Name
        SuitePrefix     = $suitePrefix
        SuiteClassName  = $suiteClassName
        InterfaceName   = $interfaceName
        Tests           = $tests
        Models          = $modelInfo.Models
        HasNestedModels = $modelInfo.HasNestedModels
        IsDmlSuite      = $isDmlSuite
    }
}

function Get-DialectBaseMetadata([string]$DialectName, [string]$SuitePrefix) {
    $basePath = Join-Path $abstractionsRoot "$DialectName/${DialectName}${SuitePrefix}TestSuiteBase.cs"
    if (-not (Test-Path -LiteralPath $basePath)) {
        return $null
    }

    $text = [System.IO.File]::ReadAllText($basePath).Replace("`r`n", "`n")
    $hasOptionsParam = $text -match 'CreateBuilder\s*\(\s*SqlInterpolOptions\?'

    $exceptionOnlyProps = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $propHeaders = [regex]::Matches($text, 'public\s+static\s+TheoryData<[^>]+>\s+([A-Za-z0-9_]+)\s*=>')
    for ($i = 0; $i -lt $propHeaders.Count; $i++) {
        $pName = $propHeaders[$i].Groups[1].Value
        $startIdx = $propHeaders[$i].Index
        $endIdx = if (($i + 1) -lt $propHeaders.Count) { $propHeaders[$i + 1].Index } else { $text.Length }
        $slice = $text.Substring($startIdx, $endIdx - $startIdx)

        $hasException = $slice -match 'expectedExceptionType\s*:|new\s+SqlTestCase\s*\(\s*typeof\s*\('
        $hasSql = $slice -match 'expectedSql\s*:|new\s+SqlTestCase\s*\(\s*\['
        if ($hasException -and -not $hasSql) {
            [void]$exceptionOnlyProps.Add($pName)
        }
    }

    return [pscustomobject]@{
        BaseClassName      = "${DialectName}${SuitePrefix}TestSuiteBase"
        BaseFilePath       = $basePath
        HasOptionsParam    = $hasOptionsParam
        ExceptionOnlyProps = $exceptionOnlyProps
    }
}

function Quote-SqlId([hashtable]$DialectCfg, [string]$Identifier) {
    return "$($DialectCfg.OpenQuote)$Identifier$($DialectCfg.CloseQuote)"
}

function Format-QualifiedTable([hashtable]$DialectCfg, [string]$TableName, [string]$SchemaName) {
    $qTable = Quote-SqlId $DialectCfg $TableName
    if ($DialectCfg.SupportsSchemas -and -not [string]::IsNullOrWhiteSpace($SchemaName)) {
        $qSchema = Quote-SqlId $DialectCfg $SchemaName
        return "${qSchema}.${qTable}"
    }
    return $qTable
}

function Get-SqlColumnDefinition([string]$DialectName, [hashtable]$DialectCfg, $Column, [bool]$IsPrimaryKey, [bool]$IsInsertSuite) {
    $qCol = Quote-SqlId $DialectCfg $Column.ColumnName
    $rawType = $Column.ClrType.TrimEnd('?').Split('.')[-1]

    if ($IsPrimaryKey -and $rawType -in @("int", "Int32", "long", "Int64")) {
        $isBig = $rawType -in @("long", "Int64")
        if ($IsInsertSuite) {
            switch ($DialectName) {
                "PostgreSql" { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY" }
                "SqlServer"  { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) IDENTITY(1, 1) PRIMARY KEY" }
                "SqLite"     { return "$qCol INTEGER PRIMARY KEY" }
                "MySql"      { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) AUTO_INCREMENT PRIMARY KEY" }
                "Oracle"     { return "$qCol $(if ($isBig) { 'NUMBER(19)' } else { 'NUMBER(10)' }) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY" }
                "Firebird"   { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY" }
            }
        } else {
            switch ($DialectName) {
                "PostgreSql" { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) PRIMARY KEY" }
                "SqlServer"  { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) PRIMARY KEY" }
                "SqLite"     { return "$qCol INTEGER PRIMARY KEY" }
                "MySql"      { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) PRIMARY KEY" }
                "Oracle"     { return "$qCol $(if ($isBig) { 'NUMBER(19)' } else { 'NUMBER(10)' }) PRIMARY KEY" }
                "Firebird"   { return "$qCol $(if ($isBig) { 'BIGINT' } else { 'INT' }) PRIMARY KEY" }
            }
        }
    }

    $sqlType = switch ($rawType) {
        { $_ -in @("int", "Int32", "short", "Int16", "byte", "Byte") } {
            switch ($DialectName) {
                "SqLite" { "INTEGER" }
                "Oracle" { "NUMBER(10)" }
                default  { "INT" }
            }
        }
        { $_ -in @("long", "Int64") } {
            switch ($DialectName) {
                "SqLite" { "INTEGER" }
                "Oracle" { "NUMBER(19)" }
                default  { "BIGINT" }
            }
        }
        { $_ -in @("string", "String") } {
            switch ($DialectName) {
                "SqlServer" { "NVARCHAR(200)" }
                "SqLite"    { "TEXT" }
                "Oracle"    { "VARCHAR2(200)" }
                default     { "VARCHAR(200)" }
            }
        }
        { $_ -in @("bool", "Boolean") } {
            switch ($DialectName) {
                "SqlServer" { "BIT" }
                "SqLite"    { "INTEGER" }
                "MySql"     { "TINYINT(1)" }
                "Oracle"    { "NUMBER(1)" }
                default     { "BOOLEAN" }
            }
        }
        { $_ -in @("decimal", "Decimal") } {
            switch ($DialectName) {
                "SqLite" { "REAL" }
                "Oracle" { "NUMBER(18, 2)" }
                default  { "DECIMAL(18, 2)" }
            }
        }
        { $_ -in @("double", "Double", "float", "Single") } {
            switch ($DialectName) {
                "SqlServer" { "FLOAT" }
                "SqLite"    { "REAL" }
                "MySql"     { "DOUBLE" }
                "Oracle"    { "BINARY_DOUBLE" }
                default     { "DOUBLE PRECISION" }
            }
        }
        { $_ -in @("DateTime", "DateTimeOffset") } {
            switch ($DialectName) {
                "SqlServer" { "DATETIME2" }
                "SqLite"    { "TEXT" }
                "MySql"     { "DATETIME" }
                default     { "TIMESTAMP" }
            }
        }
        "DateOnly" {
            if ($DialectName -eq "SqLite") { "TEXT" } else { "DATE" }
        }
        { $_ -in @("TimeOnly", "TimeSpan") } {
            switch ($DialectName) {
                "SqLite" { "TEXT" }
                "Oracle" { "VARCHAR2(32)" }
                default  { "TIME" }
            }
        }
        "Guid" {
            switch ($DialectName) {
                "PostgreSql" { "UUID" }
                "SqlServer"  { "UNIQUEIDENTIFIER" }
                "SqLite"     { "TEXT" }
                "Oracle"     { "RAW(16)" }
                default      { "CHAR(36)" }
            }
        }
        "byte[]" {
            switch ($DialectName) {
                "PostgreSql" { "BYTEA" }
                "SqlServer"  { "VARBINARY(MAX)" }
                "MySql"      { "LONGBLOB" }
                default      { "BLOB" }
            }
        }
        default {
            # Enum types default to integer representation
            switch ($DialectName) {
                "SqLite" { "INTEGER" }
                "Oracle" { "NUMBER(10)" }
                default  { "INT" }
            }
        }
    }

    if ($Column.IsNullable) {
        return "$qCol $sqlType NULL"
    }

    $defaultClause = ""
    if ($IsInsertSuite) {
        $defaultClause = switch ($rawType) {
            { $_ -in @("bool", "Boolean") } {
                if ($DialectName -in @("PostgreSql", "Firebird")) { " DEFAULT FALSE" } else { " DEFAULT 0" }
            }
            { $_ -in @("int", "Int32", "long", "Int64", "short", "Int16", "byte", "Byte", "decimal", "Decimal", "double", "Double", "float", "Single") } {
                " DEFAULT 0"
            }
            { $_ -in @("string", "String") } {
                " DEFAULT ''"
            }
            { $_ -in @("DateTime", "DateTimeOffset") } {
                if ($DialectName -eq "SqlServer") { " DEFAULT SYSUTCDATETIME()" }
                elseif ($DialectName -eq "SqLite") { " DEFAULT CURRENT_TIMESTAMP" }
                else { " DEFAULT CURRENT_TIMESTAMP" }
            }
            default { "" }
        }
    }

    return "$qCol $sqlType$defaultClause NOT NULL"
}

function Build-DialectDdlScript([string]$DialectName, [hashtable]$DialectCfg, $SpecSuite) {
    $lines = New-Object System.Collections.Generic.List[string]
    $isInsert = $SpecSuite.SuiteFolder -match '^Insert'

    if ($SpecSuite.Models.Count -eq 0) {
        $lines.Add("-- TODO: Add $($DialectCfg.Trait) schema & seed statements for $($SpecSuite.SuiteFolder) E2E tests.")
        return ($lines -join "`n")
    }

    if ($DialectCfg.SupportsSchemas) {
        $schemas = @($SpecSuite.Models |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_.SchemaName) } |
            Select-Object -ExpandProperty SchemaName -Unique)

        foreach ($sch in $schemas) {
            switch ($DialectName) {
                "PostgreSql" {
                    $lines.Add("CREATE SCHEMA IF NOT EXISTS `"$sch`";")
                }
                "SqlServer" {
                    if ($sch -ine "dbo") {
                        $lines.Add("IF SCHEMA_ID(N'$sch') IS NULL EXEC(N'CREATE SCHEMA [$sch]');")
                    }
                }
                "MySql" {
                    $lines.Add("DROP SCHEMA IF EXISTS ``$sch``;")
                    $lines.Add("CREATE SCHEMA ``$sch``;")
                }
                "Oracle" {
                    $lines.Add("CREATE USER `"$sch`" NO AUTHENTICATION QUOTA UNLIMITED ON USERS;")
                }
            }
        }
        if ($lines.Count -gt 0) { $lines.Add("") }
    }

    for ($mIdx = 0; $mIdx -lt $SpecSuite.Models.Count; $mIdx++) {
        $model = $SpecSuite.Models[$mIdx]
        $qualTable = Format-QualifiedTable $DialectCfg $model.TableName $model.SchemaName
        $lines.Add("CREATE TABLE $qualTable (")

        for ($cIdx = 0; $cIdx -lt $model.Columns.Count; $cIdx++) {
            $col = $model.Columns[$cIdx]
            $isPk = ($cIdx -eq 0 -and $col.ColumnName -ieq "Id")
            $colDef = Get-SqlColumnDefinition $DialectName $DialectCfg $col $isPk $isInsert
            $comma = if ($cIdx -lt ($model.Columns.Count - 1)) { "," } else { "" }
            $lines.Add("    $colDef$comma")
        }

        $lines.Add(");")
        if ($mIdx -lt ($SpecSuite.Models.Count - 1)) {
            $lines.Add("")
        }
    }

    return ($lines -join "`n")
}

function Build-VerifyQueryScript([hashtable]$DialectCfg, $Model) {
    $qualTable = Format-QualifiedTable $DialectCfg $Model.TableName $Model.SchemaName
    $quotedCols = @($Model.Columns | ForEach-Object { Quote-SqlId $DialectCfg $_.ColumnName })
    $orderCol = $quotedCols[0]

    return (@(
        "SELECT $($quotedCols -join ', ')",
        "FROM $qualTable",
        "ORDER BY $orderCol"
    ) -join "`n")
}

function Build-ExpectedDataClass($SpecSuite) {
    $expectedClassName = "$($SpecSuite.SuitePrefix)ExpectedData"
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("using SqlInterpol.Testing.Xunit;")
    if ($SpecSuite.HasNestedModels) {
        $lines.Add("using static SqlInterpol.Testing.Specifications.$($SpecSuite.SuiteClassName);")
    }
    $lines.Add("")
    $lines.Add("namespace SqlInterpol.E2E.Tests;")
    $lines.Add("")
    $lines.Add("internal static class $expectedClassName")
    $lines.Add("{")

    if ($SpecSuite.Models.Count -gt 0) {
        $modelSummary = @($SpecSuite.Models | ForEach-Object {
            $propList = @($_.Columns | ForEach-Object { "$($_.PropertyName): $($_.ClrType)" }) -join ", "
            "// Model $($_.TypeName) -> $($_.TableName) ($propList)"
        })
        foreach ($ms in $modelSummary) {
            $lines.Add("    $ms")
        }
        $lines.Add("")
    }

    for ($i = 0; $i -lt $SpecSuite.Tests.Count; $i++) {
        $t = $SpecSuite.Tests[$i]
        $lines.Add("    public static SqlTestDbData $($t.ExpectedProp) { get; } = new()")
        $lines.Add("    {")
        $lines.Add("        Data = []")
        $lines.Add("    };")
        if ($i -lt ($SpecSuite.Tests.Count - 1)) {
            $lines.Add("")
        }
    }

    $lines.Add("}")
    return ($lines -join "`n")
}

function Build-DialectTestSuiteClass([string]$DialectName, [hashtable]$DialectCfg, $SpecSuite, $BaseMeta, [bool]$EmitVerify) {
    $className = "${DialectName}$($SpecSuite.SuitePrefix)TestSuite"
    $expectedClassName = "$($SpecSuite.SuitePrefix)ExpectedData"
    $defaultVerifyName = if ($EmitVerify -and $SpecSuite.Models.Count -gt 0) {
        "Verify$($SpecSuite.Models[0].TableName -replace '[^A-Za-z0-9_]', '')"
    } else {
        $null
    }

    $lines = New-Object System.Collections.Generic.List[string]
    if ($BaseMeta.HasOptionsParam) {
        $lines.Add("using SqlInterpol.Configuration;")
    }
    $lines.Add("using SqlInterpol.E2E.Tests.Shared;")
    $lines.Add("using SqlInterpol.E2E.Tests.Shared.Fixtures;")
    $lines.Add("using SqlInterpol.Testing.Xunit;")
    $lines.Add("using $($DialectCfg.BaseUsing);")
    $lines.Add("using Xunit;")
    $lines.Add("")
    $lines.Add("namespace $($DialectCfg.Namespace);")
    $lines.Add("")
    $lines.Add("[Trait(`"Category`", `"$($DialectCfg.Trait)`")]")
    $lines.Add("[Trait(`"Category`", `"E2E`")]")
    $lines.Add("[Collection(`"$($DialectCfg.Collection)`")]")
    $lines.Add("public partial class $className : $($BaseMeta.BaseClassName)")
    $lines.Add("{")
    $lines.Add("    private readonly $($DialectCfg.Fixture) _fixture;")
    $lines.Add("")
    $lines.Add("    public $className($($DialectCfg.Fixture) fixture)")
    $lines.Add("    {")
    $lines.Add("        _fixture = fixture;")
    $lines.Add("    }")
    $lines.Add("")

    if ($BaseMeta.HasOptionsParam) {
        $lines.Add("    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)")
        $lines.Add("        => _fixture.CreateBuilder(options);")
    } else {
        $lines.Add("    public override SqlBuilder CreateBuilder()")
        $lines.Add("        => _fixture.CreateBuilder();")
    }

    $lines.Add("")
    $lines.Add("    protected override void ConfigureE2E(SqlTestCase testCase, string testName)")
    $lines.Add("    {")
    $lines.Add("        SqlTestE2EConfig config = testName switch")
    $lines.Add("        {")

    foreach ($t in $SpecSuite.Tests) {
        if ($BaseMeta.ExceptionOnlyProps.Contains($t.DataProperty)) {
            $lines.Add("            nameof($($t.MethodName)) => SqlTestE2EConfig.Skip(`"Throws expected exception at build time.`"),")
            continue
        }

        if ($DefaultMode -eq "Skip") {
            $lines.Add("            nameof($($t.MethodName)) => SqlTestE2EConfig.Skip(`"TODO: Configure E2E seed and expected data.`"),")
            continue
        }

        $seedExpr = switch ($SeedLayout) {
            "PerTest" { "SqlScriptExecute.Seed(testName)" }
            "Init"    { "SqlScriptExecute.None" }
            "None"    { "SqlScriptExecute.None" }
        }

        $isReturningTest = $t.MethodName -match 'Returning'
        if ($defaultVerifyName -and -not $isReturningTest) {
            $lines.Add("            nameof($($t.MethodName)) => new($seedExpr, $expectedClassName.$($t.ExpectedProp), SqlScriptExecute.Verify(`"$defaultVerifyName`")),")
        } else {
            $lines.Add("            nameof($($t.MethodName)) => new($seedExpr, $expectedClassName.$($t.ExpectedProp)),")
        }
    }

    $lines.Add("            _ => _fixture.Unmapped(testName)")
    $lines.Add("        };")
    $lines.Add("")
    $lines.Add("        _fixture.PrepareTest(suiteFolder: `"$($SpecSuite.SuiteFolder)`", config, testCase);")
    $lines.Add("    }")
    $lines.Add("}")

    return ($lines -join "`n")
}

# Discover all specification suites
$allSuiteDirs = @(Get-ChildItem -LiteralPath $specsRoot -Directory | Sort-Object Name)
$parsedSuites = @()
foreach ($dir in $allSuiteDirs) {
    $parsed = Parse-SpecificationSuite $dir
    if ($null -ne $parsed) {
        $parsedSuites += $parsed
    }
}

if ($List -or -not $Suite -or $Suite.Count -eq 0) {
    $rows = foreach ($ps in $parsedSuites) {
        $implementedCount = 0
        foreach ($d in $DialectConfigs.Keys) {
            $e2eCs = Join-Path $e2eDialectsRoot "$d/$($ps.SuiteFolder)/${d}$($ps.SuitePrefix)TestSuite.cs"
            if (Test-Path -LiteralPath $e2eCs) { $implementedCount++ }
        }

        $status = if ($implementedCount -eq $DialectConfigs.Count) {
            "Complete ($implementedCount/$($DialectConfigs.Count))"
        } elseif ($implementedCount -gt 0) {
            "Partial  ($implementedCount/$($DialectConfigs.Count))"
        } else {
            "Pending  (0/$($DialectConfigs.Count))"
        }

        [pscustomobject]@{
            Suite    = $ps.SuiteFolder
            Prefix   = $ps.SuitePrefix
            SqlTests = $ps.Tests.Count
            Models   = $ps.Models.Count
            E2E      = $status
        }
    }

    $rows | Format-Table -AutoSize
    if (-not $List -and (-not $Suite -or $Suite.Count -eq 0)) {
        Write-Host "Pass -Suite <SuiteName> (e.g. -Suite Select) to scaffold E2E files." -ForegroundColor Yellow
    }
    return
}

$requestedSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($s in $Suite) {
    foreach ($token in ($s -split ',')) {
        if (-not [string]::IsNullOrWhiteSpace($token)) {
            [void]$requestedSet.Add($token.Trim())
        }
    }
}

$selectedSuites = @($parsedSuites | Where-Object {
    $requestedSet.Contains($_.SuiteFolder) -or $requestedSet.Contains($_.SuitePrefix)
})

if ($selectedSuites.Count -eq 0) {
    throw "No matching specification suites found for: $($Suite -join ', '). Run with -List to inspect valid suite names."
}

foreach ($spec in $selectedSuites) {
    Write-Host "`n=== Scaffolding E2E Suite: $($spec.SuiteFolder) ($($spec.Tests.Count) [SqlTest] methods, $($spec.Models.Count) table models) ===" -ForegroundColor Cyan
    $emitVerify = [bool]$IncludeVerify -or $spec.IsDmlSuite

    # 1. Shared ExpectedData file
    $expectedPath = Join-Path $e2eDataRoot "$($spec.SuitePrefix)ExpectedData.cs"
    $expectedCode = Build-ExpectedDataClass $spec
    [void](Write-GeneratedFile $expectedPath $expectedCode)

    # 2. Per-dialect TestSuite + SQL scripts
    foreach ($dName in $Dialect) {
        $dCfg = $DialectConfigs[$dName]
        $baseMeta = Get-DialectBaseMetadata $dName $spec.SuitePrefix
        if ($null -eq $baseMeta) {
            Write-Warning "Skipping ${dName}: could not find ${dName}$($spec.SuitePrefix)TestSuiteBase.cs"
            continue
        }

        $suiteOutDir = Join-Path $e2eDialectsRoot "$($dCfg.Folder)/$($spec.SuiteFolder)"
        $suiteCsPath = Join-Path $suiteOutDir "${dName}$($spec.SuitePrefix)TestSuite.cs"
        $suiteCsCode = Build-DialectTestSuiteClass $dName $dCfg $spec $baseMeta $emitVerify
        [void](Write-GeneratedFile $suiteCsPath $suiteCsCode)

        $ddlSql = Build-DialectDdlScript $dName $dCfg $spec

        if ($SeedLayout -eq "Init") {
            $initFileName = if ($spec.IsDmlSuite) { "001_CreateTables.sql" } else { "001_Seed.sql" }
            $initPath = Join-Path $suiteOutDir "Db/Scripts/`$Init/$initFileName"
            [void](Write-GeneratedFile $initPath $ddlSql)
        } elseif ($SeedLayout -eq "PerTest") {
            foreach ($t in $spec.Tests) {
                if ($baseMeta.ExceptionOnlyProps.Contains($t.DataProperty)) { continue }
                $seedPath = Join-Path $suiteOutDir "Db/Scripts/Seed/$($t.MethodName).sql"
                [void](Write-GeneratedFile $seedPath $ddlSql)
            }
        }

        if ($emitVerify -and $spec.Models.Count -gt 0) {
            foreach ($m in $spec.Models) {
                $vName = "Verify$($m.TableName -replace '[^A-Za-z0-9_]', '')"
                $verifyPath = Join-Path $suiteOutDir "Db/Scripts/Verify/$vName.sql"
                $verifySql = Build-VerifyQueryScript $dCfg $m
                [void](Write-GeneratedFile $verifyPath $verifySql)
            }
        }
    }
}
