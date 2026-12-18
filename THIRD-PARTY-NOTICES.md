# Third-party data

The offline dictionary file (`src/EasyEnglish.App/Assets/Dictionary/en-vi.db`), built by `tools/build-dictionary.ps1`,
ships inside the app package and contains data from:

- **Vietnamese Wiktionary** (https://vi.wiktionary.org), English entries as extracted by Wiktextract and published by
  kaikki.org (https://kaikki.org/viwiktionary/). Licensed under the Creative Commons Attribution-ShareAlike 4.0
  licence (https://creativecommons.org/licenses/by-sa/4.0/). The glosses, parts of speech and IPA transcriptions were
  converted to SQLite; forms such as "Quá khứ của take" were turned into links to their headword.
  Tatu Ylonen, *Wiktextract: Wiktionary as Machine-Readable Structured Data*, LREC 2022, pp. 1317-1325.
- **ECDICT lemma list** (`lemma.en.txt`) by Linwei, https://github.com/skywind3000/ECDICT, MIT licence (text below).

## Licence of `en-vi.db`

`en-vi.db` is an adaptation of the Wiktionary data above, so it is itself licensed under the Creative Commons
Attribution-ShareAlike 4.0 licence (ShareAlike): https://creativecommons.org/licenses/by-sa/4.0/ . Changes made:

- converted from the kaikki.org JSON extract to SQLite;
- English entries only;
- part-of-speech codes (kaikki's English `pos`) split from the Vietnamese part-of-speech labels;
- forms such as "Quá khứ của take" turned into links to their headword.

## ECDICT licence

```
MIT License

Copyright (c) 2025 Linwei

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

Source: https://github.com/skywind3000/ECDICT/blob/master/LICENSE
