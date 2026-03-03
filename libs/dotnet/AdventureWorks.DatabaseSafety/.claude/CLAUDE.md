# AdventureWorks Database Safety

The rules that stop a tool from writing to a source database. DbReset (`tools/console-apps/AdventureWorks.DbReset.Console`) uses them now, and the seeder (Epic 1026) will. Each tool binds `DatabaseSafetyOptions` from its own configuration section.

- **What the rules protect:** the database named by `SnapshotSource`, any database carrying the source marker, and any database whose name does not match `TargetNamePattern`. `DualRoleSafetyValidator` runs the rules in the order 1, 3, 2, 4, 5 and reports the first failure:
  - Rule 1: the target must not use the same `ConnectionStrings` key as the source.
  - Rule 2: the target must not resolve to the source's server and database.
  - Rule 3: both connection strings must exist.
  - Rule 4: the target database name must match `TargetNamePattern`.
  - Rule 5: the target must not carry the source marker extended property.
- **A rule key never changes.** Operators and logs match on the text of `FailedRule`. Reason messages may be reworded.
- **Fail closed:** the marker query treats only SQL error 4060 (the database does not exist) as "no marker". Every other error reaches the caller. Once the caller's token is cancelled, the query throws `OperationCanceledException` instead, never "no marker".
- **Tests:** `dotnet test --project libs/dotnet/AdventureWorks.DatabaseSafety.Tests/AdventureWorks.DatabaseSafety.Tests.csproj`. `SqlExceptionFactory.cs` in that folder is also compiled into DbReset's tests.
