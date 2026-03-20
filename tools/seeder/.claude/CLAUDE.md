# AdventureWorks Seeder

A library that adds repeatable test data to AdventureWorks databases. It has the recipe pipeline, repeatable values, mangling, registration, a loader that turns JSON presets into recipes, and a committer that saves through the repositories. It has no domain recipes or presets yet.

- **It is a test harness.** It is never deployed, and nothing in `apps/` references it.
- **References:** the API's Application, Common, Domain and Infrastructure.Persistence projects, plus `AdventureWorks.Connections` and `AdventureWorks.DatabaseSafety`. Never reference `AdventureWorks.API`; `ProjectReferenceTests` fails if a direct or indirect reference appears.
- **Do not change the API only to suit the seeder.**
- **Generators must be repeatable.** The same seed has to give the same data, so generators do not use `Random.Shared`, `Guid.NewGuid()` or the current time.
- **Seed every generator with `ItemSeedMixer.Mix(seed, index)`.** `seed + index` would give two items the same values.
- **The run ID in `RunIdMangler` is the only random value in the seeder.**
- **The order of a run is guard, steps, committer.** Only the committer writes to the database.
- **A failed or cancelled run leaves the rows it saved**, because a run is not one transaction. Clean up with `dbreset reset`.
- **Steps add parents before children.** A child points at its parent (`child.Parent = parent`). Do not add it to the parent's collection: saving the parent would save it too, and its own `AddAsync` would then insert it again.
- **A new preset field goes in the C# model and in `preset.schema.json` together**, including the arguments of a recipe. The loader reads the model, and editors read the schema.
- **Use one DI scope per run.** The run ID and the entities the `DbContext` tracks last as long as the scope.
- **No T-SQL in C# for calibration constants.** The query goes in `AdventureWorks.Seeder/README.md`, inside `<details>`.

## Configuration

A host calls `AddSeeder(configuration, options)`. It supplies `ConnectionStrings:{target}` and `ConnectionStrings:{source}` from user secrets or environment variables, plus `DatabaseSafety:SnapshotSource` and `DatabaseSafety:TargetNamePattern`. Writing to the source database also needs `DatabaseSafety:AllowDevDatabase` and `SeederRunOptions.AllowDevDatabaseForRun`.

## Build and test

Run from the repository root. Neither command needs a database or a connection string; without one, the SQL Server tests are skipped.

```bash
dotnet build tools/seeder/AdventureWorks.Seeder.slnx
dotnet test --solution tools/seeder/AdventureWorks.Seeder.slnx
```

The SQL Server tests run when `ConnectionStrings:AdventureWorks_Integration` is set in user secrets or environment variables. They write to that database and delete their own rows.

```bash
dotnet user-secrets set "ConnectionStrings:AdventureWorks_Integration" "<connection string>" --project tools/seeder/AdventureWorks.Seeder.Tests
```
