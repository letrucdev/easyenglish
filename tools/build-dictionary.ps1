# Downloads the dictionary sources and builds src/EasyEnglish.App/Assets/Dictionary/en-vi.db (decisions D35, D46).
# Sources: English entries of Vietnamese Wiktionary extracted by kaikki.org (CC BY-SA 4.0) and the ECDICT lemma list
# (MIT). Both are pinned by SHA-256 (D85): a file that changed upstream stops the build until its new hash is
# reviewed and written below. A source already downloaded with the right hash is reused.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sources = Join-Path $root 'artifacts\dictionary-source'
$outputFolder = Join-Path $root 'src\EasyEnglish.App\Assets\Dictionary'

$downloads = @(
    @{
        File = 'kaikki-vi-english.jsonl'
        Url = 'https://kaikki.org/viwiktionary/Ti%E1%BA%BFng%20Anh/kaikki.org-dictionary-Ti%E1%BA%BFngAnh.jsonl'
        Sha256 = 'FF14C25AACE0A80C8480B2A90A351381DAE76D1065F818A106F2C7DF2F26F44D'
    },
    @{
        File = 'lemma.en.txt'
        # ECDICT commit 61e71e93 (2021-02-12), the last change to lemma.en.txt.
        Url = 'https://raw.githubusercontent.com/skywind3000/ECDICT/61e71e9384e45358a905e7d08f9d81d6e7f4cb36/lemma.en.txt'
        Sha256 = 'E255B097404E3E0052060E2DDF6E15A1414F577071D63D51D2CA0CE9DACEE0FC'
    }
)

New-Item -ItemType Directory -Force $sources | Out-Null
foreach ($source in $downloads) {
    $path = Join-Path $sources $source.File
    if (-not (Test-Path $path) -or (Get-FileHash $path -Algorithm SHA256).Hash -ne $source.Sha256) {
        Invoke-WebRequest $source.Url -OutFile $path
    }

    $hash = (Get-FileHash $path -Algorithm SHA256).Hash
    if ($hash -ne $source.Sha256) {
        throw "$($source.File) changed upstream (SHA-256 $hash). Review the new data, then update its hash in this script."
    }
}

dotnet run --project (Join-Path $root 'tools\EasyEnglish.DictionaryBuilder') -c Release -- `
    (Join-Path $sources 'kaikki-vi-english.jsonl') (Join-Path $sources 'lemma.en.txt') $outputFolder
