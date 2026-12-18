# Relational databases (SQL)

Apply this file whenever a change touches a relational database: tables, columns, indexes, constraints, migrations,
seed data, or queries (raw SQL, a query builder or an ORM). Section 1 belongs to the interview; the others belong to
steps 3 to 6. The depth of the database in use (its types, locking, query planner, extensions) comes from its agent
skills, section 9.

## 1. Ask the user first

Read the existing schema, the migrations and the conventions docs first. Ask every question below that the project's
conventions file or decision log does not already answer, with a recommended answer (the convention the existing
schema already follows, if it follows one consistently), and record the answers in the project's conventions file.

1. **Naming of tables and columns**: `snake_case` (`created_at`, `order_items`) or `PascalCase` (`CreatedAt`,
   `OrderItems`). Always the user's decision: name both options in the question, even when the existing schema
   suggests one, never pick one silently, and never mix the two in one schema.
2. **Storage of date-times**, when the change adds one: the database's native timestamp type in UTC (`timestamptz` in
   PostgreSQL, `DATETIME`/`TIMESTAMP` in MySQL; stored as a number internally) or a numeric Unix epoch (`BIGINT`
   milliseconds). Either way, never text (section 5).

## 2. Design: at least third normal form

- A new or changed schema is in at least third normal form (3NF): every non-key column depends on the key, the whole
  key, and nothing but the key. No repeated groups, no comma-separated lists in a column, no column that can be
  derived from another column of the same row or from another table.
- Denormalizing (a duplicated column, a stored total, a summary table, a JSON column holding relational data) is
  allowed only for a stated benefit: a measured or clearly expected performance gain, simpler maintenance, an audit
  snapshot that must not change. Write the reason, what keeps the copy correct (a trigger, a transaction, a job) and
  the trade-off in the decision log, and point to it with a one-line comment in the migration.
- Relations are real foreign keys with an explicit `ON DELETE` rule, unless the project records why not.

## 3. Columns: types, sizes, values

- **The smallest type that fits the documented range**: `BOOLEAN` for flags, `SMALLINT` or `INTEGER` before
  `BIGINT`, `DECIMAL(p, s)` for money (never float), the native `UUID` type where the database has one.
- **No oversized lengths.** A `VARCHAR` length comes from the business documents or a standard (email 254, ISO country
  code 2, E.164 phone 16 with the `+`) and from the same constant the validation uses ([clean-code.md](clean-code.md), "Named
  values"). `VARCHAR(255)` by habit, `TEXT` for a short code, or `CHAR(n)` for values of varying length is a finding.
- **Columns compared in code hold English codes, not local-language text.** Statuses, types, roles and other values
  used in `WHERE`, `JOIN`, `CASE` or comparisons in code are stable English codes (`ACTIVE`, `PENDING`, `ADMIN`) from
  an enum ([clean-code.md](clean-code.md), "Enums"), stored with the database's enum type, a check constraint or a
  lookup table. Never store display text such as "Đang hoạt động" or "Hủy" in them. The label shown to users comes
  from the project's texts or localisation files.
- **`NOT NULL` unless the business documents allow the value to be missing.**

## 4. Defaults belong in the database

A value that every new row must have gets its default in the schema: `created_at DEFAULT now()` (or
`CURRENT_TIMESTAMP`), `status DEFAULT 'PENDING'`, `role DEFAULT 'USER'`, a generated identity or UUID key. Then every
insert path (the app, a script, a manual fix, another service) gets the same value.

Setting such a default only in code (an ORM `@default` that does not reach the migration, an entity constructor, a
service method) needs the user's approval and a written reason, for example a value the database cannot compute.
Ask the user, and record the reason in the decision log. When the ORM can emit the database default
(`@default(now())` in Prisma, `->useCurrent()` in Laravel, `@CreationTimestamp` with a column default in Hibernate),
use that so code and schema agree.

## 5. Date-times are not text

Store date-times as the type the user chose in section 1. Text such as `DD-MM-YYYY` or `2026-12-13 10:00` breaks
sorting, range queries, time-zone handling and indexes. Text is allowed only with a written reason in the decision
log, for example a value kept exactly as an external system sent it, next to a parsed native column. A date without a
time uses the native `DATE` type.

## 6. Queries: injection, N+1, indexes

- **No SQL injection.** Every value reaches the database as a bound parameter of the driver, query builder or ORM
  (`$1`, `?`, `:name`, the ORM's query API). Never build SQL by concatenating or interpolating input, including in
  `LIKE`, `IN (...)` and `ORDER BY`. Identifiers that come from input (a sort column, a direction) are mapped through
  an allowlist of enum members. Raw SQL helpers that interpolate (`$queryRawUnsafe`, `whereRaw` with a built string,
  `createNativeQuery` with concatenation) are findings.
- **No N+1 queries.** A loop that runs one query per row is replaced with the ORM's eager loading or a join
  (`include`/`with`/`JOIN FETCH`/`select_related`/`prefetch_related`), one batched `WHERE id IN (...)`, or a batching
  loader such as DataLoader for GraphQL. Check by logging the queries of one request, or with a test that asserts the
  query count where the stack allows it.
- **Every index serves a real query, and no index is redundant.** Add an index for a documented query's `WHERE`, `JOIN`
  or `ORDER BY`, and confirm it with `EXPLAIN` on realistic data. Do not add:
  - an index on a primary key or unique column (the constraint already makes one);
  - an index whose columns are a leading prefix of another index (`(a)` next to `(a, b)`);
  - the same index twice under different names, or an index for a query nobody runs.
  Foreign key indexes follow the database: MySQL InnoDB creates them, PostgreSQL does not, so add one in PostgreSQL
  where the key is joined on or its parent rows are deleted.

## 7. Pagination, sorting, search and filtering run in the database

A list that can grow is paginated, sorted, searched and filtered by the backend, in the database query, and the API
returns one page.

- **Pagination**: `LIMIT` with `OFFSET`, or keyset (cursor) pagination (`WHERE (created_at, id) < ($1, $2) ORDER BY
  created_at DESC, id DESC LIMIT $3`) for large tables, deep pages or infinite scroll, through the ORM's own API
  where it has one. The page size has a default and a maximum, both named constants, and the response says how to
  get the next page (a total count, or the next cursor).
- **Sorting**: `ORDER BY` in the query, on columns from an allowlist (section 6), ending with a unique column (such as
  `id`) so pages are stable.
- **Search and filtering**: `WHERE` conditions with bound parameters; for text search, the database's own feature
  (PostgreSQL full-text search or `pg_trgm`, MySQL `FULLTEXT`) or a search engine the project already uses, rather
  than `LIKE '%term%'` on a large table.
- **Indexes** back the filter and sort columns of these queries (section 6), confirmed with `EXPLAIN`.

Signs of doing it in the wrong place: fetching every row and then calling `slice`, `filter`, `sort` or `find` on the
result in the backend; an endpoint that returns the whole table for the frontend to page, sort or search; a frontend
table component paginating or filtering data it received in full.

Doing any of these outside the database (in backend memory or in the frontend) needs the user's approval and a
written reason, for example a list that is fixed and small by design (a dozen countries or settings). Ask the user,
and record the reason in the decision log.

## 8. Concurrency: no lost updates, no duplicates

Treat every write as if two requests run it at the same moment, whether or not the business documents mention
concurrency. Search the change for these patterns:

- **Check-then-act**: read to check that a value is free or a limit is not reached, then insert or update (a unique
  email, a seat, a coupon used once, a daily quota).
- **Read-modify-write**: read a value into code, change it, write it back (a stock count, a balance, a counter, a
  status moving from `PENDING` to `PAID`).
- **Repeated delivery**: the same request or message arriving twice (a double-clicked submit, a client or gateway
  retry, a webhook resent, a queue consumer with at-least-once delivery).
- **Reads outside the lock**: rows read with a plain `SELECT` before or beside a locking read in the same transaction,
  then used to decide a write ([examples.md](examples.md)).

Fix each with the first option that holds, in this order:

1. **A constraint** the database enforces: `UNIQUE`, a `CHECK` constraint, or in PostgreSQL an exclusion constraint
   for overlapping values (`EXCLUDE USING gist (during WITH &&)`). Catch the violation and map it to the documented
   error.
2. **One atomic statement**, then check the affected row count:
   - a guarded update: `UPDATE stock SET qty = qty - $1 WHERE id = $2 AND qty >= $1`, or a status change guarded by
     its current value (`WHERE status = 'PENDING'`);
   - an upsert: in PostgreSQL `INSERT … ON CONFLICT (email) DO NOTHING` or `… ON CONFLICT (email) DO UPDATE SET name
     = EXCLUDED.name` (`DO UPDATE` needs the conflict target); in MySQL `INSERT … VALUES (…) AS new ON DUPLICATE KEY
     UPDATE name = new.name` (the row alias, since `VALUES()` in the update clause is deprecated).
   MySQL reports the rows actually changed, not the rows matched, unless the connection sets `CLIENT_FOUND_ROWS`;
   PostgreSQL's `UPDATE count` includes matched rows whose values did not change.
3. **Optimistic locking** when the decision needs code between read and write and conflicts are rare: a `version`
   column through the ORM's own support (`@Version` in Jakarta Persistence, `#[Version, Column(type: 'integer')]` in
   Doctrine; both throw `OptimisticLockException` on a conflict), or an update with `WHERE id = $1 AND version = $2`
   that sets `version = version + 1` and checks the affected row count. Document the reaction to a conflict (retry,
   or report it to the user).
4. **A pessimistic lock** when conflicts are frequent: `SELECT … FOR UPDATE` on every row the decision reads, inside
   an explicit transaction (MySQL takes no row lock in autocommit mode), with rows locked in the same order
   everywhere and no network call inside the transaction. Retry the whole transaction when the database reports a
   deadlock.
5. **A stricter isolation level** only where it detects the conflict, with a retry of the whole transaction on a
   serialization failure (SQLSTATE `40001`): PostgreSQL's `REPEATABLE READ` or `SERIALIZABLE`. MySQL InnoDB already
   runs `REPEATABLE READ` by default, and its plain reads do not protect a read-modify-write: use option 2 or 4 there.

Repeated delivery gets an **idempotency key**: the client or the message carries a unique id, stored under a `UNIQUE`
constraint in the same transaction as the effect, so the second delivery returns the first result. A lock held
outside the database (Redis or similar) is not a substitute for any of the above; use one only with the user's
approval and a written reason, and keep the database constraint as the last guard.

Every fix gets the concurrent test of the workflow's step 6, and the verify checklist's "Concurrency holds" item.

## 9. Agent skills and review for every database change

- Look up the agent skills of the database and of the ORM or migration tool in use, as
  [library-first.md](library-first.md) section 3 says, and prefer the vendor's: for example
  `supabase/agent-skills@supabase-postgres-best-practices` or `neondatabase/agent-skills` for PostgreSQL,
  `planetscale/database-skills@mysql` for MySQL, `prisma/skills` for Prisma. Ask before installing; once approved,
  follow them within the official documentation (the workflow's step 2).
- Every change to the schema or to queries is reviewed against this file before it is merged, with the
  `research-first-review` skill or the database skill's own review, including the generated migration SQL.
- Migrations come from the migration tool's own command ([library-first.md](library-first.md) section 4). Ask the
  user before a migration that drops or rewrites data.

**Record**: the naming and date-time answers, the normal form of the new tables and every denormalization with its
reason, defaults set in code with the user's approval and reason, the indexes added with the query each serves, each
concurrent write found and the fix chosen for it (section 8), any pagination, sorting, search or filtering done outside
the database with the user's approval and reason, and the database skills found and the user's decisions.
