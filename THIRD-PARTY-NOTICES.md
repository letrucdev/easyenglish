# Third-party data

The offline dictionary file (`src/EasyEnglish.App/Assets/Dictionary/en-vi.db`), built by `tools/build-dictionary.ps1`,
contains data from:

- **Vietnamese Wiktionary** (https://vi.wiktionary.org), English entries as extracted by Wiktextract and published by
  kaikki.org (https://kaikki.org/viwiktionary/). Licensed under the Creative Commons Attribution-ShareAlike 4.0
  licence (https://creativecommons.org/licenses/by-sa/4.0/). The glosses, parts of speech and IPA transcriptions were
  converted to SQLite; forms such as "Quá khứ của take" were turned into links to their headword.
  Tatu Ylonen, *Wiktextract: Wiktionary as Machine-Readable Structured Data*, LREC 2022, pp. 1317-1325.
- **ECDICT lemma list** (`lemma.en.txt`) by Linwei, https://github.com/skywind3000/ECDICT, MIT licence.
