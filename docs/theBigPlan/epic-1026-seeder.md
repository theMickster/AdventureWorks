# Epic 1026: AdventureWorks Seeder Library, CLI and API - Features to Flesh Out and Order

Source: [Azure DevOps Epic 1026](https://dev.azure.com/mletofsky/JustForFun/_workitems/edit/1026), parent Epic 1025, queried 2026-12-25. This is a snapshot. Re-query ADO before acting on it.

## Status

The epic is In Progress, but none of its 12 features has started. All 12 are New.

Every feature has a description and acceptance criteria, so each is specified at feature level. What is missing is the story breakdown: no feature has any child stories.

The only child item under the epic is Bug 1039, under feature 1037.

The epic itself has no dependency links.

## Features

| ID   | Type            | Feature                                          | Waits on (in this epic)            |
| ---- | --------------- | ------------------------------------------------ | ---------------------------------- |
| 1027 | Enabler Feature | Shared database target safety guard              | none                               |
| 1028 | Enabler Feature | Seeder library foundation                        | 1027                               |
| 1029 | Enabler Feature | Person and customer write repositories           | none                               |
| 1030 | Enabler Feature | Sales order write path                           | none                               |
| 1031 | Feature         | Customer and store seeding                       | 1028, 1029                         |
| 1032 | Feature         | Sales order seeding                              | 1030, 1031                         |
| 1033 | Feature         | Seeder CLI and preset catalog                    | 1027, 1031, 1032                   |
| 1034 | Enabler Feature | Play-ID tracking and cleanup                     | 1028                               |
| 1035 | Feature         | Seeder API                                       | 1027, 1031, 1032, 1034             |
| 1036 | Enabler Feature | Bulk committer for load-sized presets            | 1032, 1033, 1034                   |
| 1037 | Enabler Feature | HR, Purchasing and Production write repositories | Bug 1039 (see Blockers)            |
| 1038 | Feature         | HR, Purchasing and Production seeding            | 1031, 1034, 1037                   |

## Order

The order follows the dependency links. Features in the same layer can run in parallel.

### Layer 0: start now

1. 1027 Shared database target safety guard.
2. 1029 Person and customer write repositories.
3. 1030 Sales order write path.
4. 1037 HR, Purchasing and Production write repositories. Bug 1039 is now Done (see Blockers).

### Layer 1

5. 1028 Seeder library foundation, after 1027.

### Layer 2

6. 1031 Customer and store seeding, after 1028 and 1029.
7. 1034 Play-ID tracking and cleanup, after 1028. Can run in parallel with 1031.

### Layer 3

8. 1032 Sales order seeding, after 1030 and 1031.
9. 1038 HR, Purchasing and Production seeding, after 1031, 1034 and 1037.

### Layer 4

10. 1033 Seeder CLI and preset catalog, after 1027, 1031 and 1032.
11. 1035 Seeder API, after 1027, 1031, 1032 and 1034.

### Layer 5

12. 1036 Bulk committer for load-sized presets, after 1032, 1033 and 1034. Its first acceptance criterion requires the repository-path timing to be recorded before any bulk code is written.

### Critical path

1027 → 1028 → 1031 → 1032 → 1033 → 1036. Feature 1035 also runs off 1032.

## Blockers and Links to Epic 1040

Epic 1040 (API Round 3) waits on three of these features, so 1030 and 1037 should start early.

- 1030 blocks 1051 and story 1085 in Epic 1040. Story 1085 is the place-order endpoint.
- 1037 blocks 1053, 1054, and stories 1089 and 1101 in Epic 1040.
- 1028 blocks 1048 and story 1096 in Epic 1040.

Bug 1039, "Create employee and create sales person save the person as an Individual Customer", was blocking 1037 and story 1114 in Epic 1040. It was filed 2026-12-24 and closed to Done on 2026-12-25. The fix is in commit `16481b1`, dated 2026-02-11. `EmployeeRepository.cs:63` and `SalesPersonRepository.cs:59` now set `PersonTypeConstants.Employee` and `PersonTypeConstants.SalesPerson`. The closure rests on reading the code, not on a test run. The ADO comment on 1039 says so.

## Scope to Split Into Stories

These are the scope items already written in each feature. Each feature's acceptance criteria should become the story tests.

- **1027**: move `DualRoleSafetyValidator` and its related types into `libs/dotnet/AdventureWorks.DatabaseSafety`; add the dev-database opt-in (config setting and per-run flag); unit tests for Rules #1 to #5. DbReset's verbs, exit codes and rules do not change.
- **1028**: `tools/seeder/` with its own `.slnx`; pipeline (`RecipeBuilder`, `IStep`/`IAsyncStep`, `RecipeExecutor`, `SeederContext`, `ICommitter`); `ItemSeedMixer`, `Distribution<T>`, `ManglerService`; preset loader with JSON schema; the safety guard runs before any step.
- **1029**: Person write path in one transaction; computed `Customer.AccountNumber`; `ICreditCardRepository` for CreditCard and PersonCreditCard.
- **1030**: `SalesOrderHeader` and `SalesOrderDetail` mappings with `UseSqlOutputClause(false)` and computed columns; header plus details plus sales reasons as one aggregate; `CurrencyRate` write; reads for `SpecialOfferProduct` and `CountryRegionCurrency`.
- **1031**: factories for Person, Address, Email, Phone, CreditCard, Store, Customer; `IndividualCustomerRecipe`, `StoreRecipe`, and their scenes; store contacts, addresses and store customers; mangling for emails, rowguids and card numbers.
- **1032**: `SalesOrderRecipe` and `SalesOrderScene`; channel rules; lines per order by channel; currency by territory; measured distributions recorded with their SQL; a generator guard that rejects any `(SpecialOfferID, ProductID)` pair not in the data.
- **1033**: verbs `customers`, `stores`, `preset --list | --name`; flags `--seed`, `--mangle`, `-t/--target`, `--output json`, dev-database opt-in; presets `dev.small`, `e2e.sales`, `e2e.stores`; README showing reset then seed. The epic says CommandLineParser 2.9.1 is already pinned by DbReset.
- **1034**: idempotent DbUp script for `seeder.PlayItem`; committer tracks root rows; `PlayDataCleaner` with parameterized set-based deletes in a fixed order, in one transaction; delete by play ID, batch, or older than a date.
- **1035**: `POST /seed`, `POST /query`, `DELETE /seed/{playId}`, `DELETE /seed/batch`, `DELETE /seed`; `/alive` and `/version`; hosted cleanup job every 15 minutes; per-environment API key; `X-Correlation-Id`; Aspire resource that starts only on request.
- **1036**: measure a 30,000-order preset on the repository path and record the decision; only if the timing justifies it, a `BulkCommitter` on `SqlBulkCopy` with `FireTriggers | CheckConstraints`; `load.*` presets.
- **1037**: `EmployeeDepartmentHistory` initial insert; `SalesPersonQuotaHistory` and `SalesTerritoryHistory` writes; `ProductVendor` write; `PurchaseOrderHeader` and `PurchaseOrderDetail` aggregate insert; `WorkOrder` and `WorkOrderRouting` write.
- **1038**: `EmployeeRecipe`, `SalesPersonRecipe`, `VendorRecipe`, `PurchaseOrderRecipe`, `WorkOrderRecipe` and matching scenes; cleanup extended to these tables, with the Employee and Vendor `INSTEAD OF DELETE` triggers disabled and re-enabled inside the cleanup transaction.

## Notes

- Feature 1034 adds a DbUp script. Follow `database/dbup/.claude/CLAUDE.md`.
- Feature 1028 may add a new package such as Bogus. Any new package must have been published at least 7 days ago.
- Feature 1029 excludes "the PersonTypeId Bug" from its scope. That bug is probably 1039 (see Blockers).
- Feature 1036's first criterion is a decision gate. Do not write bulk code until the timing is recorded on the feature.
