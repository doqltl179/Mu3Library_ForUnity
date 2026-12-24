---
id: dbt
title: dbt
kind: framework
applies_to: ["**/models/**/*.sql", "**/models/**/*.yml", "**/macros/**/*.sql", "**/dbt_project.yml"]
related: [sql, python]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://docs.getdbt.com/docs/introduction", "https://docs.getdbt.com/reference/node-selection/syntax", "https://docs.getdbt.com/docs/build/incremental-models", "https://docs.getdbt.com/docs/build/data-tests", "https://docs.getdbt.com/docs/dbt-versions/dbt-upgrade", "https://docs.getdbt.com/docs/dbt-versions/dbt-upgrade/upgrading-to-v2", "https://docs.getdbt.com/docs/dbt-versions/dbt-upgrade/upgrading-to-v1.12", "https://docs.getdbt.com/docs/dbt-versions", "https://docs.getdbt.com/docs/local/install-dbt", "https://docs.getdbt.com/docs/platform/platform-cli-migration", "https://docs.getdbt.com/reference/commands/version", "https://docs.getdbt.com/docs/build/empty-flag", "https://pypi.org/project/dbt/"]
---

# dbt

## Detect
- `dbt_project.yml`: `name`, `profile`, `require-dbt-version`, paths (`model-paths`, `macro-paths`, `test-paths`, `snapshot-paths`, `seed-paths`), `vars`, and folder-level configs (`+materialized`, `+schema`).
- Major version and adapter: `dbt --version` prints one line for v2 (`dbt 2.0.1`), `Core:` and `Plugins:` lists for v1, and `Cloud CLI - …` for the dbt platform's CLI. In Python dependencies, read the version as well as the name: v1 is `dbt-core` plus `dbt-<adapter>`; v2 is `dbt` 2.x (`dbt-oss` for its open-source runtime), or a binary from Homebrew, winget, or the installer that no dependency file lists; `dbt==1.0.0.*` is the dbt platform's CLI; an unpinned `dbt` installs v2. v2 has no adapter packages: read the warehouse from `type` in `profiles.yml`. Flags and strictness differ between them (see «Version Notes»).
- Packages: `packages.yml` or `dependencies.yml`, pinned in `package-lock.yml`; install with `dbt deps`.
- Profiles: `profiles.yml` in `~/.dbt/`, the project directory, or `DBT_PROFILES_DIR`; it holds credentials and is not committed. Note the available targets (for example `dev`, `ci`, `prod`).
- Layers and naming the project uses, for example `staging/` (`stg_`), `intermediate/` (`int_`), `marts/` (`fct_`, `dim_`).
- SQL lint config, for example `.sqlfluff`.

## Conventions
- Reference models with `{{ ref('model') }}` and raw tables with `{{ source('source', 'table') }}` declared in YAML; never hard-code database or schema names, which breaks lineage, environments, and selection.
- One model per file; the file name is the model name and is unique across the project.
- Staging models map 1:1 to sources and only rename, cast, and lightly clean; joins and business logic go downstream.
- Choose materialization per model: `view` (default), `table`, `incremental`, `ephemeral`, or `materialized_view` where the adapter supports it; use snapshots to keep slowly changing history.
- Incremental models: filter new rows inside `{% if is_incremental() %}` against `{{ this }}`; set `unique_key` and an `incremental_strategy` the adapter supports; set `on_schema_change`; add a lookback window when data arrives late.
- Test each model's primary key with `unique` and `not_null`; add `relationships` and `accepted_values` where they encode real rules. Singular tests are SQL files in `tests/` that return failing rows.
- Document models and columns with `description` in YAML next to the model; reuse long text with `{% docs %}` blocks.
- List columns explicitly in marts instead of `select *`.
- Reuse macros from installed packages (for example `dbt_utils`) and dbt's cross-database macros before writing adapter-specific SQL.

## Verify
- Prefer `commands.build` and `commands.test`.
- `dbt parse` catches project and YAML errors; `dbt compile -s <model>` writes rendered SQL to `target/compiled/` for debugging Jinja.
- `dbt build -s <model>+` runs and tests the model and everything downstream; preview a selection with `dbt ls -s <selector>`.
- `dbt build -s <model> --empty` validates SQL against the warehouse without reading data.
- CI-style runs: `dbt build -s state:modified+ --defer --state <prod-artifacts-dir>`.
- Run against the development target. Get explicit confirmation before `--target prod` or `--full-refresh` on an incremental model; both rewrite production data or rebuild expensive tables.

## Pitfalls
- `dbt run` skips tests; use `dbt build` to run and test in DAG order.
- An incremental model without a correct `unique_key` duplicates rows or fails merges.
- Changing an incremental model's columns or logic without `on_schema_change` or `--full-refresh` leaves stale or missing columns.
- `is_incremental()` is false on the first run and on full refresh; the model must build correctly without the filter.
- Editing `target/`, `dbt_packages/`, or `logs/`: they are generated and not committed.
- Macros that query the warehouse (`run_query`) get no results at parse time; guard them with `{% if execute %}`.
- Committing credentials in `profiles.yml`; read secrets with `{{ env_var('NAME') }}`.

## Version Notes
- Generic tests are declared under `data_tests:` (the older `tests:` key is still accepted), and YAML `unit_tests:` exist from dbt Core 1.8 (as of 2026-12, per dbt upgrade guides).
- The `--empty` flag exists from dbt Core 1.8 (as of 2026-12, per dbt docs).
- dbt v2 (2.0, 2026-09-14) is the default install: `pip install dbt` gives v2, where it gave the dbt platform's CLI before that date, so reinstalling an unpinned `dbt` changes the engine. v1 goes on as `dbt-core`, whose 1.12 has active support until July 2027. v2 is one binary without a Python runtime that downloads its adapter drivers on the first run; it supports BigQuery, Databricks, Redshift, and Snowflake, and a few others in beta, preview, or the CLI only. Never switch a project's major version unasked (as of 2026-12, per docs.getdbt.com install, version, CLI migration, and v2 upgrade pages).
- dbt v2 raises errors for what v1 accepted: `--models`, `--model`, and `-m` (use `--select` or `-s`), unknown flags, misspelled configs, unexpected or duplicate YAML keys, and unused config paths in `dbt_project.yml`; `dbt parse` also fails on missing macros, adapter methods, generic tests, and variables. To prepare a v1 project, fix its deprecations with `dbt-autofix` and try `--use-v2-parser` (1.12, beta). v2 writes a manifest v1 can read, so `state:` and `--defer` work across both (as of 2026-12, per the dbt v1.12 and v2 upgrade guides).
