# Epic 1040: AdventureWorks API Round 3 - Status and Ordered Work

Source: Azure DevOps Epic 1040, queried 2026-12-25. This is a snapshot. Re-query ADO before acting on it.

## Status

Features: 2 of 20 Done (1041, 1042), 1 In Progress (1043), 17 New.

Stories: 5 of 62 Done, 1 Committed (1075), 56 New.

The five Done stories (1061, 1064, 1065, 1066, 1070) match the five `feat(api)` commits from `85efd48` to `5477ad3`. The Definition of Done items (Postman requests, k6 smoke checks, `EntityChangedNotification`) were not checked.

| ID   | State       | Wave    | Feature                                                  |
| ---- | ----------- | ------- | -------------------------------------------------------- |
| 1041 | Done        | wave-1  | Assembly navigation, components and where-used           |
| 1042 | Done        | wave-1  | Work order operations and work center hours              |
| 1043 | In Progress | wave-1  | Vendor sourcing data and purchase order search           |
| 1044 | New         | wave-1  | Inventory ledger across live and archived transactions   |
| 1045 | New         | wave-2  | Enabler: Role-based authorization and HR field redaction |
| 1046 | New         | wave-2  | Complete sales order detail                              |
| 1047 | New         | wave-2  | Exchange rates and state tax rates                       |
| 1048 | New         | wave-2  | Special offer eligibility and management                 |
| 1049 | New         | wave-2  | Order quote                                              |
| 1050 | New         | wave-3  | Enabler: Sales order saga changes for API-created orders |
| 1051 | New         | wave-3  | Order placement, cancellation and saga status            |
| 1052 | New         | wave-3  | Inventory transfers and adjustments                      |
| 1053 | New         | wave-3  | Work order lifecycle                                     |
| 1054 | New         | wave-3  | Purchase order workflow                                  |
| 1055 | New         | wave-4  | Material requirements planning                           |
| 1056 | New         | fill-in | Catalog content: descriptions, photos and documents      |
| 1057 | New         | fill-in | Product affinity and customer segments                   |
| 1058 | New         | fill-in | Recruiting: job candidates                               |
| 1059 | New         | fill-in | Stores near a location                                   |
| 1060 | New         | fill-in | Bulk product import and order export                     |

## Blockers Outside This Epic

These four items sit under Epic 1026 (Seeder library, CLI and API, In Progress). All are New.

- **1030** Enabler, Sales order write path. Blocks 1085 (Place a sales order), and so feature 1051. The epic's headline criterion, `POST /api/v1/sales-orders`, cannot complete without it.
- **1037** Enabler, HR, Purchasing and Production write repositories. Blocks 1089 and 1101, and so features 1053 and 1054.
- **1039** Bug, "Create employee and create sales person save the person as an Individual Customer". Child of 1037. Blocks 1114.
- **1028** Enabler, Seeder library foundation. Blocks 1096.

## Ordered Work

The waves follow the epic's build order: finish a wave before starting the next. Fill-in items sit outside the waves.

### Wave 1

1. Ledger chain (feature 1044): 1063 → 1068 → 1074.
2. In parallel with step 1: 1069, 1075, 1080 (feature 1043). None depends on another. Closing all three closes 1043.

### Wave 2

3. Start 1062 (Define app roles and authorization policies) first. It is the hub. These wait on it: 931, 1067, 1073, 1085, 1086, 1089, 1092, 1101, 1102, 1108, 1118, 1119.
4. In parallel with step 3, no predecessors: 1071, 1078, 1072, 1081, 1076, 1082.
5. After 1062: 931, 1067, 1073, and 1086 → 1091 → 1096. Story 1096 also waits on external 1028.
6. Quote chain: 1072 → 1077; 1076 + 1082 → 1079; 1077 + 1079 + 1081 → 1084.

### Wave 3

7. Start now, no predecessors: 1083, 1087, 1088, 1093.
8. Order and saga: 1099 after 1087. 1085 after 1062, 1083, 1084, 1087, 1093 and external 1030. Then 1090 and 1104 after 1085. 1095 after 1085 and 1099.
9. Inventory: 1092 after 1088 and 1062 → 1097 and 1100. 1094 after 1089 and 1092. 1111 after 1092 and 1106.
10. Work orders: 1089 after 1062 and external 1037 → 1098 (also after 1092).
11. Purchasing: 1101 after 1062 and external 1037 → 1106 → 1111.

### Wave 4

12. 1102 → 1107 → 1112 → 1117. Story 1117 also needs 1089 and 1101. Story 1102 technically needs only 1062, but the wave rule holds it back.

### Fill-in

Fill-in items can start any time once their predecessors are done.

13. Start now, no predecessors: 1103, 1105, 1109, 1110, 1113, 1115, 1116, 1121.
14. After dependencies: 1108 (after 1062); 1119 (after 1062 and 1113); 1118 (after 1062 and 1076); 1120 (after 1116); 1114 (after 1108 and external 1039).

### Critical Path to Order Placement

Quote pricing and tax feed 1085: 1072 → 1077 → 1084 → 1085. Then 1095 closes the cancel path. External 1030 must also be done before 1085 can close.

## Notes

- Feature 1043 is a formal predecessor of 1054 and 1055 under the epic's derivation rule. The only story-level link is 1101 and 1112 → 1065, which is Done. The open stories in 1043 do not block purchasing or MRP.
- Story 931, "AW API - HR - Add Role-Based Authorization to Department Reporting Endpoints", under feature 1045, was untagged. Its title breaks the `API:` pattern and it overlaps with 1067 and 1073. It stays in the epic, tagged `api-round-3; wave-2` on 2026-12-25. Its title was left unchanged.
- Related item 774 (activity feed) is out of scope for this epic, per the epic description.

## Open Stories by Feature

- **1043** (wave-1): 1069 List the products a vendor supplies; 1075 List a vendor's contacts and addresses (Committed); 1080 Search purchase orders across vendors.
- **1044** (wave-1): 1063 Page through a product's transactions with a cursor; 1068 Page through the full inventory ledger; 1074 k6: measure ledger paging at depth.
- **1045** (wave-2): 931 Department reporting authorization (see Notes); 1062 Define app roles and authorization policies; 1067 Require a role on existing write endpoints; 1073 Restrict pay history and redact HR fields.
- **1046** (wave-2): 1071 Add shipping, payment, currency and sales reasons to order detail; 1078 Add product, offer and tracking data to order lines.
- **1047** (wave-2): 1072 Read exchange rate history for a currency pair; 1077 Convert an amount at a historical rate; 1081 List a state's tax rates.
- **1048** (wave-2): 1076 Extend the No Discount offer and cover new products; 1082 List the offers a product qualifies for; 1086 Create and update special offers; 1091 Assign products to a special offer; 1096 Seeder: create special offers from a recipe.
- **1049** (wave-2): 1079 Price order lines with dealer pricing and the best offer; 1084 Add tax, freight and currency to a quote.
- **1050** (wave-3): 1083 Stop the saga writing duplicate ledger rows; 1087 Record saga failures on the order; 1093 Authorize payment for the order total; 1099 Cancel an order while payment is pending.
- **1051** (wave-3): 1085 Place a sales order; 1090 Reject duplicate order submissions with an idempotency key; 1095 Cancel a sales order; 1104 Read an order's saga status.
- **1052** (wave-3): 1088 Detect concurrent inventory writes; 1092 Transfer stock between locations; 1097 Adjust stock with a reason; 1100 List inventory movements.
- **1053** (wave-3): 1089 Create a work order; 1094 Issue components to a work order; 1098 Complete a work order.
- **1054** (wave-3): 1101 Create a purchase order; 1106 Approve or reject a purchase order; 1111 Receive a purchase order.
- **1055** (wave-4): 1102 Start a planning run and poll its status; 1107 Calculate net component requirements; 1112 Suggest purchase and work orders; 1117 Release a suggested order.
- **1056** (fill-in): 1103 Read a product model's description by culture; 1109 Download a product photo; 1113 List a product's documents; 1119 Download a document.
- **1057** (fill-in): 1105 List products bought together; 1110 Segment customers by recency, frequency and spend; 1115 Report customer retention by cohort.
- **1058** (fill-in): 1108 Read job candidates and parsed resumes; 1114 Hire a job candidate.
- **1059** (fill-in): 1116 Return coordinates on store addresses; 1120 Find stores within a radius.
- **1060** (fill-in): 1118 Import products from CSV; 1121 Export sales orders as CSV.
