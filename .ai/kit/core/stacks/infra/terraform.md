---
id: terraform
title: Terraform / OpenTofu
kind: infra
applies_to: ["**/*.tf", "**/*.tfvars", "**/*.tofu", "**/*.tftest.hcl", "**/.terraform.lock.hcl"]
related: [kubernetes, docker, github-actions]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://developer.hashicorp.com/terraform/docs", "https://developer.hashicorp.com/terraform/language", "https://developer.hashicorp.com/terraform/cli/commands", "https://github.com/hashicorp/terraform/releases", "https://opentofu.org/docs/", "https://github.com/opentofu/opentofu/releases"]
---

# Terraform / OpenTofu

## Detect
- Binary: `terraform` or `tofu`, from `commands.*`, CI workflows, version files (`.terraform-version`, `.opentofu-version`, `.tool-versions`, `mise.toml`), or `*.tofu` files (OpenTofu only). Use one binary per state; never mix them.
- Orchestration that owns plan and apply, for example Terragrunt (`terragrunt.hcl`), Atlantis (`atlantis.yaml`), or HCP Terraform; follow its workflow.

## Conventions
- Keep state in a remote backend with locking.
- Refactor without recreating: move addresses with `moved {}` blocks, adopt existing infrastructure with `import {}` blocks, and stop managing a resource without destroying it with `removed {}` blocks.
- Give variables `type` and `description`, plus `validation` for constrained inputs; give outputs `description`.
- Add `lifecycle { prevent_destroy = true }` to stateful resources (databases, storage holding data).

## Verify
1. `terraform init -backend=false`, then `terraform validate` (no state or credentials needed).
2. `terraform plan -out=<file>` when credentials and backend access are available. Report every destroy, every replacement (`-/+`, "forces replacement"), and every change outside the intended scope.
3. Never run `apply`, `destroy`, CLI `import`, `state mv|rm|push`, `force-unlock`, or `init -migrate-state` without explicit user confirmation.

## Version Notes
- `moved` blocks need Terraform 1.1+, `import` blocks 1.5+, `terraform test` 1.6+, `removed` blocks 1.7+ (as of 2026-10, per Terraform docs). Check OpenTofu's docs for its own version of each feature.
- Ephemeral resources (1.10+) and write-only arguments (1.11+) keep secret values out of Terraform state; check the project's version and provider support first (as of 2026-10, per Terraform release notes).
- OpenTofu forked from Terraform 1.5 and features diverge after that; OpenTofu 1.8+ reads `*.tofu` files, which take precedence over `.tf` files of the same name (as of 2026-10, per OpenTofu docs).
