---
id: rust
title: Rust
kind: language
applies_to: ["**/*.rs"]
related: []
volatility: volatile
reviewed: 2026-12-23
sources: ["https://doc.rust-lang.org/book/", "https://doc.rust-lang.org/cargo/", "https://doc.rust-lang.org/cargo/faq.html", "https://doc.rust-lang.org/edition-guide/", "https://doc.rust-lang.org/stable/releases.html", "https://blog.rust-lang.org/", "https://nexte.st/"]
---

# Rust

## Verify
- Lint: `commands.lint`, or `cargo clippy --workspace --all-targets --all-features -- -D warnings`.
- Tests: `commands.test`, or `cargo test --workspace`; narrow with `cargo test -p <crate> <name_filter>`. When the project uses `cargo nextest run`, also run `cargo test --doc`, because nextest does not run doctests (as of 2026-12, per nexte.st).
- Crates with optional features: also `cargo check --no-default-features`.

## Version Notes
- A stable release ships every six weeks, so read the current one on the releases page instead of assuming it; the latest edition is 2024. Check `rust-version` and `rust-toolchain.toml` before using a recently stabilized API (as of 2026-12, per doc.rust-lang.org releases and the Rust book).
- Edition 2024 is stable since Rust 1.85. In it, `std::env::set_var`/`remove_var` are `unsafe`, `extern` blocks need `unsafe extern`, `#[no_mangle]` becomes `#[unsafe(no_mangle)]`, and Cargo defaults to the MSRV-aware resolver `"3"`; a virtual workspace has no package edition, so set `resolver = "3"` in `[workspace]` explicitly (as of 2026-12, per doc.rust-lang.org edition-guide).
- Migrate editions with `cargo fix --edition` as a separate change, never mixed into feature work.
- Async closures (`async || {}`) are stable since 1.85; let chains (`if let Some(a) = x && let Some(b) = y`) need Rust 1.88+ and edition 2024, and fail to compile in earlier editions (as of 2026-12, per doc.rust-lang.org releases).
- `cargo new` tracks `Cargo.lock` in version control by default for every package, libraries included; keep the project's existing choice and never add `Cargo.lock` to `.gitignore` only because the crate is a library (as of 2026-12, per the Cargo FAQ).
