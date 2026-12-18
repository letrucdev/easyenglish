# Checks the page layout rules of docs/ui-layout.md that a machine can check. Run before committing UI changes:
#   .\tools\check-layout.ps1
# Exit code 1 lists each broken rule with its file and line. XAML is read as XML, so an attribute on a continuation
# line is checked like any other.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Xml.Linq

$app = Join-Path $PSScriptRoot '..\src\EasyEnglish.App'
$xamlNamespace = 'http://schemas.microsoft.com/winfx/2006/xaml'
# A <!-- layout-exception: why --> comment excuses a MaxWidth within this many lines below it (rule 1).
$exceptionLookBack = 3
$problems = [System.Collections.Generic.List[string]]::new()

function Get-Attribute([System.Xml.Linq.XElement] $element, [string] $name, [string] $namespace = '') {
    $attribute = $element.Attribute([System.Xml.Linq.XName]::Get($name, $namespace))
    if ($null -eq $attribute) { return $null }
    return $attribute.Value
}

$files = Get-ChildItem (Join-Path $app 'Pages'), (Join-Path $app 'Controls') -Filter *.xaml
foreach ($file in $files) {
    $document = [System.Xml.Linq.XDocument]::Load($file.FullName, [System.Xml.Linq.LoadOptions]::SetLineInfo)
    $relative = Resolve-Path -LiteralPath $file.FullName -Relative
    $elements = @($document.Descendants())
    $exceptionLines = @($document.DescendantNodes() |
        Where-Object { $_ -is [System.Xml.Linq.XComment] -and $_.Value -match 'layout-exception' } |
        ForEach-Object { ([System.Xml.IXmlLineInfo]$_).LineNumber })

    # Rule 1: no MaxWidth on layout elements. A stretched element with MaxWidth is centred once its slot is wider,
    # and inside a ScrollViewer it can be shifted and cut off. Use controls:ContentColumn, or a Grid column
    # (MaxWidth on a ColumnDefinition or RowDefinition is fine: the grid hands the rest to the other columns).
    # A layout-exception comment excuses only that MaxWidth, never rules 2 and 3.
    foreach ($element in $elements) {
        if ($null -eq (Get-Attribute $element 'MaxWidth') -or $element.Name.LocalName -in 'ColumnDefinition', 'RowDefinition') {
            continue
        }

        $line = ([System.Xml.IXmlLineInfo]$element).LineNumber
        $excused = @($exceptionLines | Where-Object { $line - $_ -ge 0 -and $line - $_ -le $exceptionLookBack }).Count -gt 0
        if (-not $excused) {
            $problems.Add("${relative}:${line}: MaxWidth on a layout element; use controls:ContentColumn (or mark a deliberate case with <!-- layout-exception: why -->).")
        }
    }

    # Rule 6: an empty state is centred in the area it replaces, never pinned to the top.
    foreach ($element in $elements | Where-Object { $_.Name.LocalName -eq 'EmptyState' }) {
        if ((Get-Attribute $element 'VerticalAlignment') -eq 'Top') {
            $problems.Add("${relative}:$(([System.Xml.IXmlLineInfo]$element).LineNumber): EmptyState pinned to the top; leave it centred in the area it replaces.")
        }
    }

    if ($file.DirectoryName -notlike '*\Pages') {
        continue
    }

    # Rule 2: every page derives from ResponsivePage, which switches its Wide/Narrow states while measuring.
    if (-not ($elements | Where-Object { (Get-Attribute $_ 'Name' $xamlNamespace) -eq 'Narrow' })) {
        $problems.Add("${relative}: page has no Narrow visual state.")
    }

    $code = "$($file.FullName).cs"
    if ($document.Root.Name.LocalName -ne 'ResponsivePage' -or -not (Test-Path -LiteralPath $code) -or -not (Select-String -LiteralPath $code -Pattern ': ResponsivePage' -Quiet)) {
        $problems.Add("${relative}: page does not derive from infra:ResponsivePage (XAML root and code-behind).")
    }

    # Rule 3: page margins come from the shared resources, so every title starts at the same place.
    foreach ($element in $elements) {
        $literalPadding = ((Get-Attribute $element 'Name' $xamlNamespace) -in 'LayoutRoot', 'ContentPanel' -and (Get-Attribute $element 'Padding') -match '^\d') -or
            ((Get-Attribute $element 'Target') -match '^(LayoutRoot|ContentPanel)\.Padding$' -and (Get-Attribute $element 'Value') -match '^\d')
        if ($literalPadding) {
            $problems.Add("${relative}:$(([System.Xml.IXmlLineInfo]$element).LineNumber): page padding is a literal; use {StaticResource PagePadding...}.")
        }
    }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Output $_ }
    exit 1
}

Write-Output "Layout rules: OK ($($files.Count) files)."
