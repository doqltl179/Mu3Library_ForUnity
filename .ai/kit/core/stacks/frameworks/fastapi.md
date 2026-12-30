---
id: fastapi
title: FastAPI
kind: framework
applies_to: []
related: [python, sql, docker]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://fastapi.tiangolo.com/", "https://fastapi.tiangolo.com/release-notes/", "https://fastapi.tiangolo.com/advanced/lifespan/", "https://fastapi.tiangolo.com/advanced/testing-lifespan/", "https://pydantic.dev/docs/validation/latest/get-started/", "https://pydantic.dev/docs/validation/latest/get-started/migration/"]
---

# FastAPI

## Detect
- FastAPI, Starlette, and Pydantic versions in `pyproject.toml` or the lockfile (`uv.lock`, `poetry.lock`, `requirements*.txt`).
- Pydantic major from usage: `model_config`, `field_validator`, `model_dump()` mean v2; `class Config`, `@validator`, `.dict()` mean v1; `from pydantic.v1 import` means v1 models running under v2, which FastAPI 0.128+ rejects.

## Conventions
- Keep separate input and output schemas (for example `UserCreate`, `UserRead`); set `response_model` or a return annotation on every endpoint so output is filtered, validated, and documented.
- Use `async def` only when the endpoint awaits async I/O; use plain `def` for blocking code, which FastAPI runs in a threadpool.
- Group routes with one `APIRouter` per domain, with `prefix` and `tags`; set `status_code` on the decorator (for example 201 on create).
- Run startup and shutdown logic in a `lifespan` context manager or, from 0.166, in lifespan dependencies (see «Version Notes»); follow the one the project uses.

## Verify
- After schema changes, check that `/openapi.json` or `/docs` shows the intended request and response models.

## Pitfalls
- `TestClient` runs `lifespan` and lifespan dependencies only inside `with TestClient(app) as client:`; use the context manager when startup state is needed, and override a lifespan dependency before entering it.

## Version Notes
- FastAPI supports Pydantic v2 since 0.100.0; `Annotated` dependencies are the documented style; `lifespan` replaces the deprecated `@app.on_event`; the `fastapi dev`/`fastapi run` CLI ships with the `fastapi[standard]` extra. From 0.166, `Depends(fn, scope="lifespan")` creates a resource once at startup and, when `fn` yields, cleans it up at shutdown; an app that passes a `lifespan` handler skips its `@app.on_event` handlers (as of 2026-12, per fastapi.tiangolo.com release notes and lifespan docs).
- Pin FastAPI and read the release notes on upgrade, since minor releases have shipped breaking changes. FastAPI 0.126+ requires Pydantic 2.7+ (Pydantic v1 dropped) and 0.135.2+ Pydantic 2.9+; 0.128+ also drops `pydantic.v1` models; 0.129+ requires Python 3.10+, and 0.162.6+ Python 3.11+ (as of 2026-12, per fastapi.tiangolo.com/release-notes).
- Breaking changes from 0.132 to 0.162 that reach application code: JSON requests without a `Content-Type` header are rejected unless `strict_content_type=False` (0.132); `router.routes` is a tree of included routers, so do not walk it (0.137); `openapi_prefix` is gone (0.145), and `FastAPI(root_path=...)` is deprecated for `fastapi run --root-path` (0.146); defaults of omitted parameters are not validated unless `validate_default=True` (0.148); empty strings in form models and unselected files count as missing (0.149, 0.150); a JSON `null` is validated as `None` instead of taking the default (0.151); `Query`, `Body`, and the other parameter functions reject unknown keyword arguments, so extra schema keys go in `json_schema_extra` (0.155); a parameter model's `extra="forbid"` also rejects fields that sibling parameters declare (0.160); omitted boolean form fields take their default or fail as missing (0.162) (as of 2026-12, per fastapi.tiangolo.com/release-notes).
