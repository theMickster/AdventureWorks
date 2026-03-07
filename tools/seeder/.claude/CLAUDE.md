# AdventureWorks Seeder

A library that adds repeatable test data to AdventureWorks databases. It has the recipe pipeline, repeatable values, mangling and registration. It has no domain recipes and no real committer yet.

- **It is a test harness.** It is never deployed, and nothing in `apps/` references it.
- **References:** the API's Application, Common, Domain and Infrastructure.Persistence projects, plus `AdventureWorks.Connections` and `AdventureWorks.DatabaseSafety`. Never reference `AdventureWorks.API`; `ProjectReferenceTests` fails if a direct or indirect reference appears.
- **Do not change the API only to suit the seeder.**
- **Generators must be repeatable.** The same seed has to give the same data, so generators do not use `Random.Shared`, `Guid.NewGuid()` or the current time.
- **Seed every generator with `ItemSeedMixer.Mix(seed, index)`.** `seed + index` would give two items the same values.
- **The run ID in `RunIdMangler` is the only random value in the seeder.**
- **The order of a run is guard, steps, committer.** Only the committer writes to the database.
- **Use one DI scope per run.** The run ID and the entities the `DbContext` tracks last as long as the scope.

## Configuration

A host calls `AddSeeder(configuration, options)` and registers an `ICommitter`. It supplies `ConnectionStrings:{target}` and `ConnectionStrings:{source}` from user secrets or environment variables, plus `DatabaseSafety:SnapshotSource` and `DatabaseSafety:TargetNamePattern`. Writing to the source database also needs `DatabaseSafety:AllowDevDatabase` and `SeederRunOptions.AllowDevDatabaseForRun`.

## Build and test

Run from the repository root. Neither command needs a database or a connection string.

```bash
dotnet build tools/seeder/AdventureWorks.Seeder.slnx
dotnet test --solution tools/seeder/AdventureWorks.Seeder.slnx
```
