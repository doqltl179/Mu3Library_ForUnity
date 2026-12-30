---
id: sql
title: SQL
kind: language
applies_to: ["**/*.sql"]
related: [dbt]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://www.postgresql.org/docs/current/", "https://www.postgresql.org/docs/release/", "https://dev.mysql.com/doc/refman/9.7/en/", "https://dev.mysql.com/doc/refman/8.4/en/", "https://www.sqlite.org/docs.html", "https://www.sqlite.org/changes.html", "https://learn.microsoft.com/en-us/sql/t-sql/language-reference"]
---

# SQL

## Conventions
- Add `ORDER BY` whenever order matters, including with row limits; paginate large tables by key (`WHERE id > ?`), not by large offsets.

## Verify
- Apply new migrations to a disposable database, then roll them back when the tool supports down migrations.

## Pitfalls
- `EXPLAIN ANALYZE` executes the statement; wrap data-modifying statements in a transaction and roll back.
- Building indexes or adding constrained columns on large tables can block writes; use online options such as PostgreSQL `CREATE INDEX CONCURRENTLY` (not allowed inside a transaction).

## Version Notes
- Check the server version before using: PostgreSQL `MERGE` (15+) and `MERGE ... RETURNING` (17+); MySQL CTEs and window functions (8.0+); SQLite `RETURNING` (3.35+) and `STRICT` tables (3.37+) (as of 2026-10, per postgresql.org, dev.mysql.com, and sqlite.org).
- `IS [NOT] DISTINCT FROM` needs SQL Server 2022+ and SQLite 3.39+; older SQLite accepts the equivalent `IS`/`IS NOT`; MySQL (through 9.7) documents only `<=>` (as of 2026-10, per learn.microsoft.com, sqlite.org, and dev.mysql.com).
- MySQL deprecates `VALUES(col)` inside `ON DUPLICATE KEY UPDATE` since 8.0.20; reference the new row through a row alias instead (8.0.19+), for example `INSERT INTO t (a, b) VALUES (?, ?) AS new ON DUPLICATE KEY UPDATE b = new.b` (as of 2026-10, per dev.mysql.com).
