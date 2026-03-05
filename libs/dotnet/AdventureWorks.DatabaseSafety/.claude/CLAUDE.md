# AdventureWorks Database Safety

The rules that stop a tool from writing to a source database. DbReset (`tools/console-apps/AdventureWorks.DbReset.Console`) uses them now, and the seeder (Epic 1026) will. Each tool binds `DatabaseSafetyOptions` from its own configuration section.

- **What the rules protect:** the database named by `SnapshotSource`, any database carrying the source marker, and any database whose name does not match `TargetNamePattern`. `DualRoleSafetyValidator` runs the rules in the order 1, 3, 2, 4, 5 and reports the first failure:
  - Rule 1: the target must not use the same `ConnectionStrings` key as the source.
  - Rule 2: the target must not resolve to the source's server and database.
  - Rule 3: both connection strings must exist.
  - Rule 4: the target database name must match `TargetNamePattern`.
  - Rule 5: the target must not carry the source marker extended property.
- **Dev-database opt-in:** the seeder will call `DatabaseTargetGuard`, which wraps the validator. DbReset calls the validator directly, so it cannot opt in; keep it that way.
  - The guard accepts the `SnapshotSource` key as a target only when the setting `DatabaseSafety:AllowDevDatabase` (default false) and the caller's per-run flag are both true. It then skips Rules 1, 2, 4 and 5, which that database fails by design, still applies Rule 3, and logs a warning with the server and database name. A connection string that names no database fails with `Rule3_TargetDatabaseMissing`, because SQL Server would open the login's default database.
  - Every other target goes through all five rules, whatever the opt-in says.
  - **The opt-in does not check the server.** If `ConnectionStrings:AdventureWorks` points at a remote server, an opted-in run writes there.
- **A rule key never changes.** Operators and logs match on the text of `FailedRule`. Reason messages may be reworded.
- **Fail closed:** the marker query treats only SQL error 4060 (the database does not exist) as "no marker". Every other error reaches the caller. Once the caller's token is cancelled, the query throws `OperationCanceledException` instead, never "no marker".
- **Tests:** `dotnet test --project libs/dotnet/AdventureWorks.DatabaseSafety.Tests/AdventureWorks.DatabaseSafety.Tests.csproj`. `SqlExceptionFactory.cs` in that folder is also compiled into DbReset's tests.
