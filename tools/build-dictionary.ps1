# Downloads the dictionary sources and builds src/EasyEnglish.App/Assets/Dictionary/en-vi.db (decision D35).
# Sources: English entries of Vietnamese Wiktionary extracted by kaikki.org (CC BY-SA 4.0) and the
# ECDICT lemma list (MIT). Run again to refresh the data.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sources = Join-Path $root 'artifacts\dictionary-source'
$output = Join-Path $root 'src\EasyEnglish.App\Assets\Dictionary\en-vi.db'
$wiktionary = Join-Path $sources 'kaikki-vi-english.jsonl'
$lemmas = Join-Path $sources 'lemma.en.txt'

New-Item -ItemType Directory -Force $sources | Out-Null
Invoke-WebRequest 'https://kaikki.org/viwiktionary/Ti%E1%BA%BFng%20Anh/kaikki.org-dictionary-Ti%E1%BA%BFngAnh.jsonl' -OutFile $wiktionary
Invoke-WebRequest 'https://raw.githubusercontent.com/skywind3000/ECDICT/master/lemma.en.txt' -OutFile $lemmas

dotnet run --project (Join-Path $root 'tools\EasyEnglish.DictionaryBuilder') -c Release -- $wiktionary $lemmas $output
