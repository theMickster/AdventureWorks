# API Load Tests (k6 + TypeScript)

## Prerequisites

- Install [k6](https://grafana.com/docs/k6/latest/set-up/install-k6/).
- Run the API locally (recommended profile: `AdventureWorks.API.LoadTesting`).

### Install k6 on macOS / Windows

- **macOS (Homebrew):**

  ```bash
  brew install k6
  ```

  - Homebrew: https://brew.sh/
  - k6 install docs: https://grafana.com/docs/k6/latest/set-up/install-k6/

- **Windows (winget - official manifest):**

  ```powershell
  winget install k6 --source winget
  ```

  - winget: https://github.com/microsoft/winget-cli
  - k6 install docs: https://grafana.com/docs/k6/latest/set-up/install-k6/

- **Windows (Chocolatey - unofficial package):**

  ```powershell
  choco install k6
  ```

  - Chocolatey: https://chocolatey.org/

- **Windows (official MSI installer):**
  - https://dl.k6.io/msi/k6-latest-amd64.msi

## Quick Start

From `apps/api-dotnet/tests/AdventureWorks.LoadTests.k6`:

```bash
./run-tests.sh smoke
./run-tests.sh load
./run-tests.sh stress
./run-tests.sh smoke-human-resources
./run-tests.sh smoke-person
./run-tests.sh smoke-production
./run-tests.sh smoke-product-review
./run-tests.sh smoke-sales-order
./run-tests.sh smoke-sales-person
./run-tests.sh smoke-store
./run-tests.sh smoke-work-order
./run-tests.sh smoke-vendor
./run-tests.sh ledger-depth
```

`load` ramps 0 → 50 VUs over 2 min, holds 50 VUs for 5 min, ramps down over 1 min.
`stress` pushes beyond that to find the breaking point. Both need `LOADTEST_*` (see below).
`ledger-depth` measures p95 latency for the first page and an archive page of the inventory ledger, each with and without filters (threshold p95 < 500ms each); it needs `LOADTEST_*` and an API pointed at the `AdventureWorks_Load` database.
Every `smoke-*` profile targets one domain, threshold p95 < 300ms unless noted, and includes at
least one negative-path check (404/400/401) alongside the happy path — read the profile source in
`profiles/` for exact endpoints and assertions.

| Profile                 | Domain                                                                                                       | Auth                                      |
| ----------------------- | ------------------------------------------------------------------------------------------------------------ | ----------------------------------------- |
| `load`                  | health, version, stores                                                                                      | required (p95 < 500ms / p99 < 1500ms)     |
| `stress`                | same as `load`, higher VUs                                                                                   | required                                  |
| `smoke-human-resources` | employees, departments, shifts                                                                               | required                                  |
| `smoke-person`          | persons, country/state                                                                                       | persons required; country/state anonymous |
| `smoke-production`      | products, product-models, categories                                                                         | categories anonymous; rest required       |
| `smoke-product-review`  | product reviews + stats                                                                                      | required                                  |
| `smoke-sales-order`     | sales-orders, dashboard, sales-reasons, territories, ship-methods, special-offers, exchange-rates, tax-rates | required                                  |
| `smoke-sales-person`    | salespersons, performance                                                                                    | required                                  |
| `smoke-store`           | stores, search, addresses, contacts                                                                          | required                                  |
| `smoke-work-order`      | work-orders + filters                                                                                        | required                                  |
| `smoke-vendor`          | vendors + filters                                                                                            | required                                  |
| `ledger-depth`          | inventory ledger paging at depth                                                                             | required                                  |

"required" means `run-tests.sh` needs `LOADTEST_*` creds or a pre-set `K6_AUTH_TOKEN`/`AUTH_TOKEN` —
no unauthenticated fallback. `smoke` (unqualified) is the exception: it runs anonymously by default
and only exercises `/health`/`/version` unless you opt in with credentials.

## Environment Variables

- `BASE_URL` (optional): defaults to `https://localhost:44369`
- `K6_AUTH_TOKEN` (preferred for protected endpoints)
- `AUTH_TOKEN` (fallback alias if `K6_AUTH_TOKEN` is not set)
- `K6_INSECURE_SKIP_TLS_VERIFY` (optional): defaults to `true` for local HTTPS certs
- `K6_COMPATIBILITY_MODE` (optional): defaults to `extended` (`base` also supported)

Example with auth token:

```bash
K6_AUTH_TOKEN="<jwt-token>" BASE_URL="https://localhost:44369" ./run-tests.sh load
```

### Automatic token acquisition (LOADTEST\_\*)

`run-tests.sh` can acquire `K6_AUTH_TOKEN` automatically via MSAL Node's ROPC (Resource Owner
Password Credential) flow, so you no longer have to paste a JWT by hand before running `load` or
`stress`. Set these five variables:

- `LOADTEST_TENANT_ID`
- `LOADTEST_CLIENT_ID`
- `LOADTEST_API_SCOPE`
- `LOADTEST_USERNAME`
- `LOADTEST_PASSWORD`

**`load` and `stress` profiles**: all five vars are required. If any is missing, the script exits
non-zero before k6 starts and names exactly which variable(s) are missing.

**`smoke` profile**: these vars are optional. If none are set, `smoke` runs unauthenticated
exactly as it always has (health/version checks only) — zero-config behavior is preserved. If you
set even one of the five vars, the script treats it as an authenticated smoke run and applies the
same fail-fast validation as `load`/`stress`.

```bash
LOADTEST_TENANT_ID="<tenant-id>" \
LOADTEST_CLIENT_ID="<client-id>" \
LOADTEST_API_SCOPE="api://<api-client-id>/.default" \
LOADTEST_USERNAME="<test-user>@<tenant>.onmicrosoft.com" \
LOADTEST_PASSWORD="<test-user-password>" \
./run-tests.sh load
```

The first time an authenticated profile actually runs, `run-tests.sh` installs the token script's
dependencies (`@azure/msal-node`, `tsx`) into a local `node_modules/` automatically via
`pnpm install --frozen-lockfile`. A pure unauthenticated `smoke` run never triggers this install.

**Security caveat**: `acquireTokenByUsernamePassword` implements the ROPC flow, which Microsoft
documents specifically for test-automation scenarios
(learn.microsoft.com/entra/identity-platform/test-automate-integration-testing) but discourages
for general use — it has no MFA support and is marked `@deprecated` in `@azure/msal-node` with no
replacement API. `LOADTEST_*` credentials must point at a dedicated test tenant and app
registration with MFA excluded via Conditional Access — never at production Entra ID
configuration.

## Reports

Each run writes reports to `tests/AdventureWorks.LoadTests.k6/results/`:

- `<profile>-summary.html`
- `<profile>-summary.json`

The profile scripts and shared helpers are written in TypeScript (`.ts`) and run directly with k6 native TS support. `handleSummary` generates local HTML/JSON reports without external runtime script imports.
