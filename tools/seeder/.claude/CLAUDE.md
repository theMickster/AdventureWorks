# AdventureWorks Seeder

A library that will add repeatable test data to AdventureWorks databases. It has no seeding code yet.

- **It is a test harness.** It is never deployed, and nothing in `apps/` references it.
- **References:** the API's Application, Common, Domain and Infrastructure.Persistence projects, plus `AdventureWorks.Connections`. Never reference `AdventureWorks.API`; `ProjectReferenceTests` fails if a direct or indirect reference appears.
- **Do not change the API only to suit the seeder.**
- **Generators must be repeatable.** The same seed has to give the same data, so generators do not use `Random.Shared`, `Guid.NewGuid()` or the current time.

## Build and test

Run from the repository root. Neither command needs a database or a connection string.

```bash
dotnet build tools/seeder/AdventureWorks.Seeder.slnx
dotnet test --solution tools/seeder/AdventureWorks.Seeder.slnx
```
