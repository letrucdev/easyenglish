---
name: research-first-review
description: Review the current changes or existing code of a project against the research-first-workflow skill, the project's own conventions and its business documents, and list every non-compliance as a bullet to fix, including how authentication and authorization are implemented and how relational databases are designed and queried. Deviations backed by a written decision are reported as intentional; anything else must be brought into line. Run it only on request, with /research-first-review in Claude Code or $research-first-review in Codex.
compatibility: Any Agent Skills client. Needs git and the research-first-workflow skill, and web search to cite sources. Meant to run only on request; agents/openai.yaml turns off implicit use in Codex, and disable-model-invocation does so in Claude Code.
disable-model-invocation: true
argument-hint: "[git ref | path | all]"
---

# Research-first review

A read-only review. It finds and explains problems; it does not edit code. Write the report in the user's language.

## 1. Pin the scope

Read the scope the user gave: the argument after the command (`/research-first-review main` in Claude Code), or the
words of the request in agents without arguments (`$research-first-review on main` in Codex):

- **Nothing**: the uncommitted changes plus the commits of the current branch since it left the default branch
  (`git diff $(git merge-base HEAD <default>)` and `git status`). On the default branch with a clean tree, ask
  whether to review the last commit or the whole project.
- **A git ref** (`main`, a SHA, `HEAD~3`): `git diff <ref>` (working tree included) and `git log <ref>..HEAD`.
- **A path, or `all`**: the existing code under that path, or the whole project (audit mode). In audit mode on a
  large project, review one feature or module per subagent in parallel when the agent supports subagents, otherwise one after
  another.

Confirm the ref resolves and the scope is not empty before going further.

## 2. Gather the yardsticks

Read all of these before judging any line. Facts come from files and searches, not from memory. Before you judge code
by a term that is unfamiliar or open to more than one reading (a business term, a pattern, a principle such as DDD or
Clean Architecture), read its authoritative source and cite it. When the source and the project disagree, or it is
still unclear, list it under "Questions for the user" and ask for the documents the user follows.

1. **Rules**: load the `research-first-workflow` skill (invoke it, or read its `SKILL.md` where the agent installs
   skills, such as `.claude/skills/`, `.agents/skills/` or `.cursor/skills/`), then read its five rule files in that
   folder: `references/library-first.md`, `references/clean-code.md`, `references/verify-checklist.md`,
   `references/security.md` and `references/database.md`. Its steps 0-6 and
   every rule in those files are the checklist. If the skill is not installed, tell the user to install it
   (`npx skills add https://github.com/letrucdev/agent-skills --skill research-first-workflow`) and stop.
2. **The project's own conventions**: `CLAUDE.md`, `AGENTS.md`, `.cursor/rules`, `.github/copilot-instructions.md`,
   `CONTRIBUTING.md`, coding-standards and architecture docs they point to, lint and format config. Where they are
   more specific than the skill, they are the rule.
3. **Business sources**: specs, requirements, use cases, user stories, glossaries, feature docs and API contracts
   (`docs/`, `specs/`, design docs, issue or ticket references in commit messages), and the reference documents
   they cite. If none exist, say so in the report and review conventions only.
4. **Decision records**: ADRs, a decisions or deviations file, notes in the instruction files, commit messages and
   PR descriptions, and code comments that state a reason (`shortcut: …`, `// intentionally …`, a suppressed lint
   rule with a reason).

## 3. Review

Check every file in scope against every rule of the yardsticks, grouped as below. Each rule broken without a decision
record is a must-fix whose fix names the constant, enum, helper, library, command or layer to use.

- **Workflow** (steps 0, 1, 2, 4, 6 and `verify-checklist.md`, every item): branch when required; callers of a
  changed function updated; sources read in the trust order of step 2 (official documentation before tutorials and
  guides, then agent skills; a tutorial cited without the official page or a note on why is a must-fix); a test that
  fails without the change; the assessment and its step 3 records present; runtime
  requirements, documented fallbacks, inputs, error precedence and concurrency checked; docs and decision log updated.
- **Library first** (`library-first.md`, every section):
  - Before reporting hand-written code as a library's job, read the official docs of the installed libraries and the
    platform, opened directly, and the registry yourself, and cite those pages (step 2's trust order).
  - Look for the signs of hand-written technical concerns the file lists, such as date or number regexes, arithmetic
    on milliseconds or offsets, manual padding and floats for money.
  - Files a library's CLI generates match its command's output.
  - Each library in use and each deep technical area touched (database, security, performance, infrastructure, …) has
    a recorded agent-skill lookup and decision, and code in that area follows the installed skill's rules.
- **Clean code** (`clean-code.md`, every section). Search the code in scope actively:
  - literals in conditions, calculations, schemas, annotations and messages (named values);
  - closed sets that are not enums, comparisons with literals, and repeated `switch` statements (enums);
  - comments and doc blocks that restate a self-explanatory name or narrate steps;
  - strings parsed again in inner layers, and one rule validated in two places;
  - user texts outside the constants holder or in another language;
  - near-copies of the same logic;
  - layers or interfaces without a real boundary;
  - test-only code in production classes;
  - the project's linter and formatter: run them on the files in scope with the project's scripts and report what
    fails. When their dependencies are not installed, ask the user before running the project's install command
    (`npm ci`, `composer install`, ...); if the user declines or cannot be asked, say in the report that lint was
    not run and give the command, and judge the config by reading it; a missing linter,
    formatter or `.editorconfig` for a language in use (fix: the language's or framework's standard tool, installed
    after the user confirms); rules disabled file-wide or without a reason; editor-only style settings that the
    repository's config does not share;
  - records, comments or commit messages not in English when the user did not ask for another language;
  - emoji in comments, commit messages, documents or product text the user did not ask for.
- **Security** (`security.md`, every section), whenever code in scope authenticates users, issues or checks tokens,
  or decides access:
  - the authentication method and authorization model are recorded with the user's decision; a missing record is a
    must-fix, and the question goes under "Questions for the user" with a recommended answer;
  - the code uses the recorded method and model, through a library that supports them, configured as its
    documentation shows; cite the documentation page;
  - each auth library, provider SDK and policy library in use has a recorded agent-skill lookup and decision
    (`security.md` › "Agent skills for the chosen auth libraries"); run `npx skills find <library>` yourself and
    name the vendor's skill when one exists and was not considered; code in that area follows the installed skill's
    rules within the official documentation;
  - search for the signs the file lists (`security.md` › "Signs of hand-written auth"): JWTs decoded without verification, `==` on secrets,
    fast hashes for passwords, non-cryptographic random tokens, inline role checks in controllers, hand-built OAuth
    redirects and cookie flags;
  - deny by default (`security.md` › "Rules the code keeps"): list every protected route, handler and query in
    scope and confirm each goes through the library's check for the specific resource and tenant, on the server;
  - roles and permissions as enums or constants; no secrets in code, the repository or logs; 401 and 403 as the
    framework returns them; no account enumeration in messages;
  - tests for an allowed user, a denied user, an anonymous request and another user's or tenant's resource.
  - a compliance requirement (PCI DSS, ISO/IEC 27001, an OWASP ASVS level) is recorded with the user's answer, or
    goes under "Questions for the user"; each security finding names its standard (`security.md` › "Standards to cite,
    always at their latest version");
  - every standard the code, its configuration or the records follow is the latest published version: check its source
    yourself (for an RFC, its "Obsoleted by" and "Updated by" lines); an older version is a must-fix unless it meets
    every condition of `security.md` › "Standards to cite, always at their latest version" (a valid reason, not
    dangerous, limited to where it is needed, approved by the user with the approver named); report one that meets
    them as intentional, and name any condition it misses;
- **Database** (`database.md`, every section), whenever code in scope defines tables, migrations or SQL queries:
  - naming (`snake_case` or `PascalCase`) and date-time storage recorded with the user's decision and followed
    consistently; a missing decision goes under "Questions for the user";
  - tables in at least 3NF; each denormalization has its reason in a decision record, otherwise must-fix;
  - SQL injection: search for SQL built by concatenation or interpolation, unsafe raw helpers and unchecked
    identifiers in `ORDER BY`;
  - N+1: search for queries inside loops and lazy relations read per row; name the eager-loading or batching API;
  - indexes: list each index with the query it serves; report indexes on primary or unique keys, leading-prefix
    duplicates, unused indexes and missing indexes for documented queries (check `EXPLAIN` when a database is
    available);
  - oversized or wrong types (`VARCHAR(255)` by habit, float for money, text for date-times without a recorded
    reason); local-language text in compared columns instead of English enum codes;
  - defaults every row needs that are set only in code without a recorded approval and reason;
  - pagination, sorting, search and filtering done outside the database without a recorded approval and reason:
    search for rows fetched in full and then sliced, filtered, sorted or searched in backend code, endpoints that
    return a whole table, frontend components that page or filter full lists, and page sizes without a maximum;
  - concurrency: search for check-then-act, read-modify-write, writes that a retry or a resent message repeats, and
    rows read outside the lock; each needs a constraint, an atomic statement, a version check, a lock or an
    idempotency key, in the order `database.md` › "Concurrency: no lost updates, no duplicates" gives, and a
    concurrent test, otherwise must-fix;
  - the database's agent-skill lookup recorded (`database.md` › "Agent skills and review for every database change").
- **UI** (the `native-ui-design` skill, every step and `references/ai-slop.md`), whenever code in scope creates or
  changes a user interface; load the skill (install it if missing:
  `npx skills add https://github.com/letrucdev/agent-skills --skill native-ui-design`):
  - the comparable products studied (URLs), and the style, brand colour and motion level recorded with the user's
    decision, the project's design system, or the user's description; a missing decision goes under "Questions for
    the user";
  - components and animation from the library order of `references/libraries-and-motion.md`, each added library
    approved by the user; decorative motion only with the user's approval; every animation behind the reduce-motion
    setting;
  - the platform's own components, text styles, colours and materials through its API, not imitations; cite the
    guideline page;
  - icons from one set, in the skill's order; search for emoji, Unicode glyphs and inline hand-drawn SVG used as icons;
  - the theme chosen (every offered theme complete), decoration from a licensed source with its credit recorded, text scaling, target sizes, headings in order, labels for screen readers;
  - each rule of `ai-slop.md` broken outside the native defaults that file exempts;
- **Business**: every rule, state, limit, permission and message in the business sources is implemented correctly in
  scope; nothing in scope contradicts them; nothing is built that they do not ask for. Quote the document line for
  each finding.

Then sort every non-compliance:

- **Intentional**: a decision record from 2.4 names this deviation and its reason. Report it with the record's
  location. If the reason no longer holds (the code changed, the record contradicts a newer one), say so.
- **Must fix**: no written record. A verbal intent, a guess or "it looks deliberate" does not count: the code must
  follow the skill and the project's rules, or the deviation must be recorded and approved by the user.

Cite a rule by its file and the exact heading of the section that holds it, copied in full from the file every time it
is cited (never shortened, never a section number from memory). Before reporting, open the code again and confirm each finding; drop any you cannot point to a line for. Do not check by
hand what the project's linter, formatter or type checker enforces; report the failures they print instead.

## 4. Report

Use this shape, headings translated into the user's language, and one bullet per finding:

```markdown
## Must fix: conventions
- `path/to/file.ext:42`: <what is wrong>. Rule: <file> › "<exact heading>" (or the skill
  step) + the rule. Fix: <the change that follows
  the convention, naming the existing helper, constants file or layer to use>.

## Must fix: security
- `path/to/file.ext:57`: <what is wrong>. Rule: `security.md` › "<exact heading>". Standard: <the standard behind
  the rule, at its latest version, with its URL>. Fix: <the library feature to use, with its documentation URL>.

## Must fix: database
- `path/to/migration.sql:12`: <what is wrong>. Rule: `database.md` › "<exact heading>". Fix: <the type,
  constraint, index, query API or default to use>.

## Must fix: UI
- `path/to/screen.ext:30`: <what is wrong>. Rule: `native-ui-design` <step or `ai-slop.md` rule>. Guideline: <the
  platform page, with its URL>. Fix: <the component, token, icon or API to use>.

## Must fix: business
- `path/to/file.ext:88`: <behaviour> contradicts <doc path or URL>: "<quoted line>". Fix: <the correct behaviour>.

## Intentional deviations
- `path/to/file.ext:120`: <deviation>. Recorded in <file:line or commit>: <reason>. <Still valid / stale, why>.

## Questions for the user
- <Only when two documents contradict each other or a business rule is ambiguous; give a recommended answer.>

**Summary**: <n> must fix (conventions), <n> must fix (security), <n> must fix (database), <n> must fix (UI),
<n> must fix (business), <n> intentional; worst issue: <one line>.
```

Leave out an empty section. End by offering to fix the must-fix items; fixes then follow the
`research-first-workflow` skill.
