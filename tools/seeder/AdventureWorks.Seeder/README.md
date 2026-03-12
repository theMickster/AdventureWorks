# AdventureWorks Seeder

A library that adds repeatable test data to AdventureWorks databases.

## Sales distributions

The shares live in [`Data/SalesDistributions.cs`](Data/SalesDistributions.cs), one field for each section below. The queries are read-only and run against `AdventureWorks`. Each stops at `OrderDate <= '2014-06-30'`, so later orders do not change the shares.

### OnlineOrderFlag

Counts online and reseller orders. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
SELECT OnlineOrderFlag, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Sales.SalesOrderHeader
WHERE OrderDate <= '2014-06-30'
GROUP BY OnlineOrderFlag
ORDER BY OnlineOrderFlag DESC;
```

</details>

### OnlineLinesPerOrder

Counts online orders by their number of lines. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
WITH Orders AS (
    SELECT COUNT(*) AS Lines
    FROM Sales.SalesOrderHeader h
    JOIN Sales.SalesOrderDetail d ON d.SalesOrderID = h.SalesOrderID
    WHERE h.OrderDate <= '2014-06-30' AND h.OnlineOrderFlag = 1
    GROUP BY h.SalesOrderID)
SELECT r.MinLines, r.MaxLines, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Orders o
JOIN (VALUES (1, 1), (2, 2), (3, 3), (4, 4), (5, 5), (6, 8)) r (MinLines, MaxLines)
    ON o.Lines BETWEEN r.MinLines AND r.MaxLines
GROUP BY r.MinLines, r.MaxLines
ORDER BY r.MinLines;
```

</details>

### ResellerLinesPerOrder

Counts reseller orders by their number of lines. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
WITH Orders AS (
    SELECT COUNT(*) AS Lines
    FROM Sales.SalesOrderHeader h
    JOIN Sales.SalesOrderDetail d ON d.SalesOrderID = h.SalesOrderID
    WHERE h.OrderDate <= '2014-06-30' AND h.OnlineOrderFlag = 0
    GROUP BY h.SalesOrderID)
SELECT r.MinLines, r.MaxLines, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Orders o
JOIN (VALUES (1, 1), (2, 3), (4, 6), (7, 10), (11, 20), (21, 30), (31, 40), (41, 50), (51, 60), (61, 72)) r (MinLines, MaxLines)
    ON o.Lines BETWEEN r.MinLines AND r.MaxLines
GROUP BY r.MinLines, r.MaxLines
ORDER BY r.MinLines;
```

</details>

### OnlineOrdersPerCustomer

Counts customers by their number of online orders. No customer has 8 to 15 online orders. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
WITH Customers AS (
    SELECT COUNT(*) AS Orders
    FROM Sales.SalesOrderHeader
    WHERE OrderDate <= '2014-06-30' AND OnlineOrderFlag = 1
    GROUP BY CustomerID)
SELECT r.MinOrders, r.MaxOrders, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Customers c
JOIN (VALUES (1, 1), (2, 2), (3, 3), (4, 4), (5, 7), (16, 28)) r (MinOrders, MaxOrders)
    ON c.Orders BETWEEN r.MinOrders AND r.MaxOrders
GROUP BY r.MinOrders, r.MaxOrders
ORDER BY r.MinOrders;
```

</details>

### ResellerOrdersPerCustomer

Counts customers by their number of reseller orders. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
WITH Customers AS (
    SELECT COUNT(*) AS Orders
    FROM Sales.SalesOrderHeader
    WHERE OrderDate <= '2014-06-30' AND OnlineOrderFlag = 0
    GROUP BY CustomerID)
SELECT r.MinOrders, r.MaxOrders, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Customers c
JOIN (VALUES (1, 3), (4, 4), (5, 7), (8, 8), (9, 11), (12, 12)) r (MinOrders, MaxOrders)
    ON c.Orders BETWEEN r.MinOrders AND r.MaxOrders
GROUP BY r.MinOrders, r.MaxOrders
ORDER BY r.MinOrders;
```

</details>

### OnlineOrderTerritoryId

Counts online orders by `TerritoryID`. Run 2026-12-31.

<details>
<summary>SQL</summary>

```sql
SELECT TerritoryID, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Sales.SalesOrderHeader
WHERE OrderDate <= '2014-06-30' AND OnlineOrderFlag = 1
GROUP BY TerritoryID
ORDER BY TerritoryID;
```

</details>

### ResellerOrderTerritoryId

Counts reseller orders by `TerritoryID`. Run 2026-12-31. Australia (9) is `0.0329` in code where the query gives `0.0328`: the rounded shares total 0.9999, and that share lost the most in rounding.

<details>
<summary>SQL</summary>

```sql
SELECT TerritoryID, CAST(COUNT(*) * 1.0 / SUM(COUNT(*)) OVER () AS decimal(5, 4)) AS Share
FROM Sales.SalesOrderHeader
WHERE OrderDate <= '2014-06-30' AND OnlineOrderFlag = 0
GROUP BY TerritoryID
ORDER BY TerritoryID;
```

</details>
