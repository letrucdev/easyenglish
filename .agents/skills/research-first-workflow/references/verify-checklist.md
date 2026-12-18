# Verify checklist

Go through every item during step 6, after the tests pass. Each one catches what tests usually miss; fix what fails and
note in the report what could not be checked.

- **Runtime requirements are declared** in the project's manifest or setup: the language version the code relies on
  (for example PHP 8.4 for `BcMath\Number`), extensions (`ext-bcmath`, `ext-intl`), and database extensions and
  privileges (for example `btree_gist` for an exclusion constraint).
- **Defaults and fallbacks follow the business documents literally.** When the documents say "otherwise use the system
  clock", an invalid value falls back instead of crashing.
- **Every input the documents provide is honoured.** When connection settings come both as one URL and as separate
  variables, both forms work.
- **Error precedence matches the documents.** Send one request that breaks two rules at once and check that the first
  rule in the documented order is the one reported.
- **Concurrency holds** for every write that two requests or messages can run at once, whether or not the documents
  mention concurrency (`database.md` › "Concurrency: no lost updates, no duplicates"). A test sends at least as many
  parallel requests as the connection pool allows, or delivers the same message twice, and asserts the result: no
  lost update, no duplicate row, no limit exceeded. It also checks that no request fails with a deadlock or timeout.
- **Access is checked on every path** when the change touches authentication or authorization: each protected
  route, handler and query goes through the library's check, and tests cover an allowed user, a denied user, an
  anonymous request and another user's or tenant's resource (`security.md` › "Rules the code keeps").
- **Database changes hold** when the change touches a relational database (`database.md`): every query binds its
  values as parameters; one request's query log shows no N+1; `EXPLAIN` uses each new index, and no new index
  duplicates another; column types and lengths match the documents; lists are paginated, sorted, searched and filtered in the query, with a maximum page size;
  the generated migration SQL was reviewed.
- **Lint and format pass** with the project's own scripts and config on every changed file; `.editorconfig` and the
  tool configs are in the repository; no rule disabled without a one-line reason; a missing linter, formatter or
  `.editorconfig` was proposed to the user, not installed unasked, and the proposal is an open question in the report
  and the decision log when the user could not be asked.
- **Every line is live**: no dead code, unused constants, sample code or dependencies left by a generator, and no build
  outputs, caches or tool folders committed.
- **Comments and records**: comments explain only the why; documents, records, comments and commit messages are in
  English unless the user asked for another language.
- **Records are complete**: the assessment lists the searches, technical concerns, agent skills and library tooling
  from step 3.
