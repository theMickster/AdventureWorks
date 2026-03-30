# AdventureWorks.DbReset.Console

CLI that resets a _test-target_ SQL Server database to a known baseline and reapplies DbUp migrations. Built so k6 load tests (Feature #670) and Playwright E2E tests (Feature #671) can start each run from deterministic data without polluting the developer's source DB.

## Getting Started

Run all commands from the **repository root**.

**Step 1 — Set user secrets.** `BaselinePath` is the **container-internal** path — SQL Server resolves it inside `tosk-mssql`. See TESTING.md's Prerequisites section for the host path and one-time permission setup.

```bash
dotnet user-secrets set "ConnectionStrings:AdventureWorks" "Server=localhost,1433;Database=AdventureWorks;User Id=sa;Password=…;Encrypt=false" --project tools/console-apps/AdventureWorks.DbReset.Console
dotnet user-secrets set "ConnectionStrings:AdventureWorks_E2E" "Server=localhost,1433;Database=AdventureWorks_E2E;User Id=sa;Password=…;Encrypt=false" --project tools/console-apps/AdventureWorks.DbReset.Console
dotnet user-secrets set "DbReset:BaselinePath" "/var/opt/mssql/backup/AdventureWorks_baseline.bak" --project tools/console-apps/AdventureWorks.DbReset.Console
```

**Step 2 — Capture a baseline.** Reads `AdventureWorks`, writes the `.bak` to `BaselinePath`, and stamps the source-marker extended property on the source DB. Re-run whenever you want to refresh the baseline from your local dev data.

```bash
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- snapshot
```

**Step 3 — Verify the baseline.** Confirms the `.bak` exists and is readable by SQL Server. Exits non-zero if missing or unreadable.

```bash
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- verify-baseline
```

**Step 4 — Reset the target database.** Orchestrates: verify-baseline → restore → migrate. `AdventureWorks` is never a valid target by design — see Dual-Role Safety Model below.

```bash
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- reset
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- reset --target AdventureWorks_Test
```

## Verbs

| Verb | What it does |
| --- | --- |
| `verify-baseline` | Confirms the `.bak` exists and is readable by SQL Server |
| `snapshot` | Backs up `SnapshotSource` to `BaselinePath`; stamps source-marker |
| `restore` | Restores `BaselinePath` to the target; drops source-marker |
| `migrate` | Runs `AdventureWorks.DbUp` migrations against the target |
| `reset` | Convenience: verify-baseline → restore → migrate |

`restore`, `migrate`, and `reset` accept `-t, --target <name>` to override `DbReset:DefaultTarget`. `snapshot` has no `--target` — it always reads from `SnapshotSource`.

## Dual-Role Safety Model

The tool refuses to run any destructive verb until five rules pass against the resolved target:

1. `SnapshotSource` and target use **different** `ConnectionStrings` keys.
2. Source and target do not resolve to the same `(Server, Database)` pair.
3. Both `ConnectionStrings` entries exist and are non-empty.
4. The target's database name matches `DbReset:TargetNamePattern` (default opts in names like `AdventureWorks_E2E`).
5. The target does NOT carry the configured source-marker extended property (`dbreset.role = source`).

- **Source-marker mechanism**: `snapshot` stamps `dbreset.role = source` as a SQL extended property on the source DB. `restore` drops it from the restored target — a restored DB cannot carry the marker even if the `.bak` came from a source DB. Rule #5 checks for this property before any destructive verb runs.
- **TargetNamePattern** is matched against `InitialCatalog` (the actual database name from the connection string), not the configuration key. Default: `^AdventureWorks_(E2E|Test|Load|Integration)([A-Za-z0-9_]*)?$`.
- **Dev DB safeguard**: `AdventureWorks` fails Rule #1 (same key as `SnapshotSource`) and carries the source-marker after first snapshot.
- **Baseline drift**: `snapshot` reads from the local dev DB, so the baseline is whichever developer's seed data last ran `snapshot`. Treat it as the current baseline, not a fixed one.

## Configuration

`appsettings.json` contains placeholders only. Real values go in user secrets (`dotnet user-secrets`) or environment variables.

```jsonc
{
  "ConnectionStrings": {
    "AdventureWorks": "...", // SnapshotSource — read-only
    "AdventureWorks_E2E": "...", // a destructive target
  },
  "DbReset": {
    "SnapshotSource": "AdventureWorks",
    "DefaultTarget": "AdventureWorks_E2E",
    "BaselinePath": "/var/opt/mssql/backup/AdventureWorks_baseline.bak", // container-internal path — set via user secrets (see TESTING.md Prerequisites)
    "TargetNamePattern": "^AdventureWorks_(E2E|Test|Load|Integration)([A-Za-z0-9_]*)?$",
    "DbUpProjectPath": "database/dbup/AdventureWorks.DbUp",
    "SourceMarker": { "Property": "dbreset.role", "Value": "source" },
  },
}
```

## Pre-Test Hook Examples

Feature #670 (k6) and Feature #671 (Playwright) authors can invoke `reset` as a pre-test setup step using these patterns.

**pnpm script (Playwright — Feature #671):** Add this to the E2E project's `package.json` scripts. The path is relative to a project inside `apps/angular-web/`; adjust the depth or use an absolute path as needed.

```json
{
  "scripts": {
    "pretest": "dotnet run --project ../../tools/console-apps/AdventureWorks.DbReset.Console -- reset",
    "test": "playwright test"
  }
}
```

**Shell script (k6 or CI — Feature #670):**

```bash
#!/usr/bin/env bash
set -euo pipefail
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- reset
k6 run tests/load/my-scenario.js
```

## Refresh the pipeline baseline

`BuildAPI` and `BuildTools` in `azure-pipelines.yml` restore their test database from an image in Azure Container Registry: SQL Server plus a baseline `.bak`. Refresh the image when the tests need newer data. New DbUp scripts do not need a refresh, because each job applies them after the restore.

You need push access to the `mickadventureworks` registry. Run every command from the repository root, in the same bash or zsh session.

**Step 1 (optional): Capture a newer baseline.** `snapshot` overwrites the baseline `.bak` in `tosk-mssql`. SQL Server cannot restore a backup from a later version, so if `tosk-mssql` runs a later build than the one in `docker/sql-baseline/Dockerfile`, update the tag and digest there first. The image must be at least 7 days old.

```bash
dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- snapshot
```

**Step 2: Start a temporary SQL Server and copy the `.bak` into it.** Set `baseline` to the path in `DbReset:BaselinePath`. If the wait takes longer than two minutes, run `docker logs baseline-sql`. The `rm` keeps the original addresses out of the image: if a later step fails, Step 5 has no `.bak` to package, so its build fails.

```bash
baseline=/var/opt/mssql/backup/adventureworks_baseline.bak
sqlImage=$(awk '$1 == "FROM" { print $2 }' docker/sql-baseline/Dockerfile)
export MSSQL_SA_PASSWORD="Aa1-$(openssl rand -hex 24)"

docker run --detach --name baseline-sql --platform linux/amd64 --publish 127.0.0.1:14330:1433 \
  --env ACCEPT_EULA=Y --env MSSQL_SA_PASSWORD "$sqlImage"
until docker logs baseline-sql 2>&1 | grep 'Recovery is complete' >/dev/null; do sleep 1; done

contextDir=$(mktemp -d)
docker cp "tosk-mssql:$baseline" "$contextDir/adventureworks_baseline.bak"
docker cp "$contextDir/adventureworks_baseline.bak" baseline-sql:/tmp/source.bak
rm "$contextDir/adventureworks_baseline.bak"
docker exec --user root baseline-sql chown mssql /tmp/source.bak
```

**Step 3: Restore it.** This also removes the source marker.

```bash
ConnectionStrings__AdventureWorks_Integration="Server=127.0.0.1,14330;Database=AdventureWorks_Integration;User Id=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True" \
DbReset__BaselinePath=/tmp/source.bak \
  dotnet run --project tools/console-apps/AdventureWorks.DbReset.Console -- restore --target AdventureWorks_Integration
```

**Step 4: Replace the addresses outside `adventure-works.com` and back up the result.** Open `sqlcmd` in the container, then paste the T-SQL below. It stops before the backup if any address is still outside `adventure-works.com`.

```bash
docker exec --interactive --tty baseline-sql \
  bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -C -I -S localhost -U sa -d AdventureWorks_Integration'
```

<details>
<summary>T-SQL: replace the addresses, check them, back up</summary>

```sql
UPDATE Person.EmailAddress
SET EmailAddress = LEFT(EmailAddress, CHARINDEX('@', EmailAddress)) + 'adventure-works.com'
WHERE EmailAddress NOT LIKE '%@adventure-works.com';
GO

IF EXISTS (SELECT 1 FROM Person.EmailAddress WHERE EmailAddress NOT LIKE '%@adventure-works.com')
    THROW 50000, 'An email address is still outside adventure-works.com.', 1;

BACKUP DATABASE AdventureWorks_Integration
TO DISK = '/tmp/adventureworks_baseline.bak'
WITH INIT, COMPRESSION, CHECKSUM;
GO

EXIT
```

</details>

**Step 5: Build the image.** The tag is the date of the baseline `.bak`. Never overwrite a tag that is already pushed: to rebuild the same baseline, add a suffix, such as `2026-05-21.1`.

```bash
baselineTag=$(docker exec tosk-mssql date --reference "$baseline" +%F)
docker cp baseline-sql:/tmp/adventureworks_baseline.bak "$contextDir/adventureworks_baseline.bak"
docker build --platform linux/amd64 --file docker/sql-baseline/Dockerfile \
  --tag "mickadventureworks.azurecr.io/adventureworks-baseline:$baselineTag" "$contextDir"

docker rm --force --volumes baseline-sql
rm -r "$contextDir"
unset MSSQL_SA_PASSWORD
```

**Step 6: Push the image, then use it.** After the push, set the `baselineTag` default in `pipelines/templates/start-sql-server.yml` to the new tag.

```bash
az acr login --name mickadventureworks
docker push "mickadventureworks.azurecr.io/adventureworks-baseline:$baselineTag"
```

## Layout

```
AdventureWorks.DbReset.Console/
├── Program.cs          # CommandLineParser MapResult dispatch
├── Verbs/              # 5 verbs + TargetableVerb base + Handlers/
├── Snapshot/           # LocalSqlServerSnapshotProvider, BACKUP/RESTORE SQL
├── Migration/          # DbUpProcessRunner
├── Configuration/      # DbResetOptions, ConfigurationValidator, DbResetDefaults
├── Resolution/         # RepoRootResolver, TargetResolver
└── Libs/               # Autofac bootstrapper
```

The safety rules (`DualRoleSafetyValidator`, Rules #1–#5) and `SqlSourceMarkerProbe` live in [`libs/dotnet/AdventureWorks.DatabaseSafety`](../../../libs/dotnet/AdventureWorks.DatabaseSafety).
