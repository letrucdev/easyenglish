# Checks the page layout rules of docs/ui-layout.md that a machine can check. Run before committing UI changes:
#   .\tools\check-layout.ps1
# Exit code 1 lists each broken rule with its file and line.
$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot '..\src\EasyEnglish.App'
$problems = [System.Collections.Generic.List[string]]::new()

$files = Get-ChildItem (Join-Path $app 'Pages'), (Join-Path $app 'Controls') -Filter *.xaml
foreach ($file in $files) {
    $lines = Get-Content -LiteralPath $file.FullName -Encoding UTF8
    $relative = Resolve-Path -LiteralPath $file.FullName -Relative

    # A layout-exception comment excuses only the MaxWidth line it stands above (rule 1), never rules 2 and 3.
    # Rule 1: no MaxWidth on layout elements. A stretched element with MaxWidth is centred once its slot is wider,
    # and inside a ScrollViewer it can be shifted and cut off. Use controls:ContentColumn, or a Grid column
    # (MaxWidth on a ColumnDefinition or RowDefinition is fine: the grid hands the rest to the other columns).
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '\bMaxWidth="' -and $lines[$i] -notmatch '<(Column|Row)Definition') {
            $from = [Math]::Max(0, $i - 3)
            $excused = ($lines[$from..$i] -match 'layout-exception').Count -gt 0
            if (-not $excused) {
                $problems.Add("${relative}:$($i + 1): MaxWidth on a layout element; use controls:ContentColumn (or mark a deliberate case with <!-- layout-exception: why -->).")
            }
        }
    }

    # Rule 6: an empty state is centred in the area it replaces, never pinned to the top.
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '<controls:EmptyState\b[^>]*VerticalAlignment="Top"') {
            $problems.Add("${relative}:$($i + 1): EmptyState pinned to the top; leave it centred in the area it replaces.")
        }
    }

    # Rule 2: every page derives from ResponsivePage, which switches its Wide/Narrow states while measuring.
    if ($file.DirectoryName -like '*\Pages') {
        if (-not ($lines -match 'x:Name="Narrow"')) {
            $problems.Add("${relative}: page has no Narrow visual state.")
        }

        $code = "$($file.FullName).cs"
        if (-not ($lines -match '^<infra:ResponsivePage$') -or -not (Test-Path -LiteralPath $code) -or -not (Select-String -LiteralPath $code -Pattern ': ResponsivePage' -Quiet)) {
            $problems.Add("${relative}: page does not derive from infra:ResponsivePage (XAML root and code-behind).")
        }
    }

    # Rule 3: page margins come from the shared resources, so every title starts at the same place.
    if ($file.DirectoryName -like '*\Pages') {
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match 'x:Name="(LayoutRoot|ContentPanel)"[^>]*Padding="\d' -or $lines[$i] -match 'Target="(LayoutRoot|ContentPanel)\.Padding" Value="\d') {
                $problems.Add("${relative}:$($i + 1): page padding is a literal; use {StaticResource PagePadding...}.")
            }
        }
    }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Output $_ }
    exit 1
}

Write-Output "Layout rules: OK ($($files.Count) files)."
