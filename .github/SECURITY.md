# Security Policy

## Reporting a Vulnerability

**Do not open a public issue.** Use GitHub's [private vulnerability reporting](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability) feature instead.

Include a description, reproduction steps, and potential impact.

## Security Practices

- No secrets in code — Azure Key Vault (prod), User Secrets (dev)
- Microsoft Entra ID authentication on all protected endpoints
- FluentValidation on all API inputs
- Entity Framework Core parameterized queries (no raw SQL concatenation)
- HTTPS enforced in all environments

### Dependency Supply Chain

The Node projects (`apps/angular-web`, `apps/functions-node`, `apps/api-dotnet/tests/AdventureWorks.LoadTests.k6`) use pnpm. Each has its own `pnpm-workspace.yaml` holding the policy, which pnpm enforces at install time.

| Control                               | Enforced by                                       | What it stops                                                                       |
| ------------------------------------- | ------------------------------------------------- | ----------------------------------------------------------------------------------- |
| 7-day release cool-off                | `minimumReleaseAge: 10080`                        | Installing any version, direct or transitive, published less than 7 days ago        |
| Publish time required                 | `minimumReleaseAgeIgnoreMissingTime: false`       | A package with no publish time skipping the cool-off                                |
| No trust downgrade                    | `trustPolicy: no-downgrade`                       | A release with weaker publishing evidence than earlier releases of the same package |
| Registry-only transitive dependencies | `blockExoticSubdeps: true`                        | Transitive dependencies fetched from git or tarball URLs                            |
| Reviewed install scripts              | `strictDepBuilds: true` and `allowBuilds`         | Dependency install scripts that nobody reviewed. Every current entry is `false`     |
| Pinned package manager                | `packageManager` in `package.json`                | Installing with a different pnpm version                                            |
| Frozen installs                       | `pnpm install --frozen-lockfile` in CI and Docker | A build resolving versions that are not in the lockfile                             |
| No download on execute                | `pnpm exec` in place of `npx`                     | Running a tool fetched at run time                                                  |

Vulnerability and registry-signature checks are `pnpm audit` and `pnpm audit signatures`. Azure Pipelines runs `pnpm audit` as an advisory step that does not fail the build.
