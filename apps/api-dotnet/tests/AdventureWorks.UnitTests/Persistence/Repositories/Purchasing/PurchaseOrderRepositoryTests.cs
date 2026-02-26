using AdventureWorks.Common.Filtering;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Infrastructure.Persistence.Repositories.Purchasing;
using AdventureWorks.Models.Features.Purchasing;
using AdventureWorks.UnitTests.Setup;
using FluentAssertions;

namespace AdventureWorks.UnitTests.Persistence.Repositories.Purchasing;

[ExcludeFromCodeCoverage]
public sealed class PurchaseOrderRepositoryTests : PersistenceUnitTestBase
{
    private readonly PurchaseOrderRepository _sut;

    public PurchaseOrderRepositoryTests()
    {
        _sut = new PurchaseOrderRepository(DbContext);
    }

    /// <summary>
    /// Seeds the Vendor and ShipMethod rows referenced by every purchase order header in this
    /// test class (BusinessEntityId 1650 / ShipMethodId 5) — required navigations for EF Core's
    /// InMemory provider, which drops the root row entirely (rather than leaving the navigation
    /// null) when a required FK doesn't resolve.
    /// </summary>
    private void SeedVendorAndShipMethod()
    {
        if (!DbContext.Vendors.Local.Any(v => v.BusinessEntityId == 1650) && !DbContext.Vendors.Any(v => v.BusinessEntityId == 1650))
        {
            DbContext.Vendors.Add(new Vendor
            {
                BusinessEntityId = 1650,
                AccountNumber = "AMERBIKE0001",
                Name = "American Bicycles and Wheels",
                CreditRating = 1,
                PreferredVendorStatus = true,
                ActiveFlag = true,
                ModifiedDate = StandardModifiedDate
            });
        }

        if (!DbContext.Set<ShipMethod>().Local.Any(s => s.ShipMethodId == 5) && !DbContext.Set<ShipMethod>().Any(s => s.ShipMethodId == 5))
        {
            DbContext.Set<ShipMethod>().Add(new ShipMethod
            {
                ShipMethodId = 5,
                Name = "CARGO TRANSPORT 5",
                ShipBase = 3.95m,
                ShipRate = 1.25m,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = StandardModifiedDate
            });
        }
    }

    /// <summary>
    /// Seeds the Product row referenced by <see cref="SeedPurchaseOrderDetail"/> (ProductId 4) —
    /// same required-navigation rationale as <see cref="SeedVendorAndShipMethod"/>. Checks both
    /// the local change tracker and the store, since <see cref="SeedPurchaseOrderDetail"/> may be
    /// called multiple times within one test before <c>SaveChangesAsync</c> is ever invoked.
    /// </summary>
    private void SeedProduct()
    {
        if (!DbContext.Products.Local.Any(p => p.ProductId == 4) && !DbContext.Products.Any(p => p.ProductId == 4))
        {
            DbContext.Products.Add(new Product
            {
                ProductId = 4,
                Name = "Headset Ball Bearings",
                ProductNumber = "BE-2908",
                MakeFlag = false,
                FinishedGoodsFlag = false,
                SafetyStockLevel = 1000,
                ReorderPoint = 750,
                StandardCost = 0m,
                ListPrice = 0m,
                DaysToManufacture = 0,
                SellStartDate = new DateTime(2008, 4, 30),
                Rowguid = Guid.NewGuid(),
                ModifiedDate = StandardModifiedDate
            });
        }
    }

    /// <summary>
    /// Seeds a purchase order header with a fully resolvable employee/person join.
    /// </summary>
    private void SeedPurchaseOrderWithEmployee(
        int purchaseOrderId,
        byte status,
        int employeeId = 261,
        string firstName = "Reinout",
        string lastName = "Hillmann")
    {
        SeedVendorAndShipMethod();

        DbContext.BusinessEntities.Add(new BusinessEntity
        {
            BusinessEntityId = employeeId,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = StandardModifiedDate
        });

        DbContext.Persons.Add(new PersonEntity
        {
            BusinessEntityId = employeeId,
            FirstName = firstName,
            LastName = lastName,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = StandardModifiedDate
        });

        DbContext.Employees.Add(new EmployeeEntity
        {
            BusinessEntityId = employeeId,
            NationalIdnumber = "111111111",
            LoginId = $"adventure-works\\employee{employeeId}",
            JobTitle = "Buyer",
            BirthDate = new DateTime(1980, 1, 1),
            MaritalStatus = "S",
            Gender = "M",
            HireDate = new DateTime(2010, 1, 1),
            SalariedFlag = true,
            CurrentFlag = true,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = StandardModifiedDate
        });

        DbContext.PurchaseOrderHeaders.Add(new PurchaseOrderHeader
        {
            PurchaseOrderId = purchaseOrderId,
            RevisionNumber = 1,
            Status = status,
            EmployeeId = employeeId,
            VendorId = 1650,
            ShipMethodId = 5,
            OrderDate = new DateTime(2011, 4, 16),
            SubTotal = 171.0765m,
            TaxAmt = 13.6861m,
            Freight = 4.2769m,
            TotalDue = 189.0395m,
            ModifiedDate = StandardModifiedDate
        });
    }

    private void SeedPurchaseOrderDetail(int purchaseOrderId, int purchaseOrderDetailId, DateTime dueDate)
    {
        SeedProduct();

        DbContext.Add(new PurchaseOrderDetail
        {
            PurchaseOrderId = purchaseOrderId,
            PurchaseOrderDetailId = purchaseOrderDetailId,
            DueDate = dueDate,
            OrderQty = 3,
            ProductId = 4,
            UnitPrice = 57.0255m,
            LineTotal = 171.0765m,
            ReceivedQty = 2m,
            RejectedQty = 1m,
            StockedQty = 1m,
            ModifiedDate = StandardModifiedDate
        });
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_UnknownId_ReturnsNull()
    {
        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(9999, TestContext.Current.CancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_FullyResolvableEmployee_MapsAllFields()
    {
        // Arrange — real AdventureWorks shape (purchase order 4, employee 261 "Reinout Hillmann").
        SeedPurchaseOrderWithEmployee(4, status: 3);
        SeedPurchaseOrderDetail(4, purchaseOrderDetailId: 5, dueDate: new DateTime(2011, 4, 30));
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(4, TestContext.Current.CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.PurchaseOrderId.Should().Be(4);
        result.Status.Should().Be(3);
        result.StatusLabel.Should().Be("Rejected");
        result.VendorId.Should().Be(1650);
        result.VendorName.Should().Be("American Bicycles and Wheels");
        result.EmployeeId.Should().Be(261);
        result.ApprovingEmployeeFullName.Should().Be("Reinout Hillmann");
        result.ShipMethodId.Should().Be(5);
        result.ShipMethodName.Should().Be("CARGO TRANSPORT 5");
        result.OrderDate.Should().Be(new DateTime(2011, 4, 16));
        result.DueDate.Should().Be(new DateTime(2011, 4, 30));
        result.SubTotal.Should().Be(171.0765m);
        result.TaxAmt.Should().Be(13.6861m);
        result.Freight.Should().Be(4.2769m);
        result.TotalDue.Should().Be(189.0395m);
        result.LineItems.Should().ContainSingle();
        result.LineItems[0].PurchaseOrderDetailId.Should().Be(5);
        result.LineItems[0].ProductId.Should().Be(4);
        result.LineItems[0].ProductName.Should().Be("Headset Ball Bearings");
    }

    [Theory]
    [InlineData((byte)1, "Pending")]
    [InlineData((byte)2, "Approved")]
    [InlineData((byte)3, "Rejected")]
    [InlineData((byte)4, "Complete")]
    public async Task GetPurchaseOrderDetailAsync_MapsAllStatusLabels(byte status, string expectedLabel)
    {
        // Arrange
        SeedPurchaseOrderWithEmployee(status, status: status, employeeId: 900 + status);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(status, TestContext.Current.CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.StatusLabel.Should().Be(expectedLabel);
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_EmployeeIdDoesNotResolve_FallsBackToUnknownEmployee_AndStillReturnsResult()
    {
        // Arrange — regression test for the null-employee-join functional requirement: EmployeeId
        // references a non-existent employee. The purchase order must still be returned, not
        // treated as not-found.
        SeedVendorAndShipMethod();

        DbContext.PurchaseOrderHeaders.Add(new PurchaseOrderHeader
        {
            PurchaseOrderId = 5001,
            RevisionNumber = 1,
            Status = 1,
            EmployeeId = 999999,
            VendorId = 1650,
            ShipMethodId = 5,
            OrderDate = new DateTime(2011, 4, 16),
            SubTotal = 100m,
            TaxAmt = 5m,
            Freight = 1m,
            TotalDue = 106m,
            ModifiedDate = StandardModifiedDate
        });
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(5001, TestContext.Current.CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.ApprovingEmployeeFullName.Should().Be("Unknown employee");
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_EmployeeExistsButPersonJoinBroken_FallsBackToUnknownEmployee()
    {
        // Arrange — the employee row exists, but its BusinessEntityId does not resolve to a Person
        // row (orphaned employee->person join). This shape does not occur naturally in the real
        // AdventureWorks dataset (confirmed via direct query), so it is constructed here.
        SeedVendorAndShipMethod();

        DbContext.BusinessEntities.Add(new BusinessEntity
        {
            BusinessEntityId = 5002,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = StandardModifiedDate
        });

        DbContext.Employees.Add(new EmployeeEntity
        {
            BusinessEntityId = 5002,
            NationalIdnumber = "222222222",
            LoginId = "adventure-works\\orphanedemployee",
            JobTitle = "Buyer",
            BirthDate = new DateTime(1980, 1, 1),
            MaritalStatus = "S",
            Gender = "M",
            HireDate = new DateTime(2010, 1, 1),
            SalariedFlag = true,
            CurrentFlag = true,
            Rowguid = Guid.NewGuid(),
            ModifiedDate = StandardModifiedDate
        });

        DbContext.PurchaseOrderHeaders.Add(new PurchaseOrderHeader
        {
            PurchaseOrderId = 5002,
            RevisionNumber = 1,
            Status = 1,
            EmployeeId = 5002,
            VendorId = 1650,
            ShipMethodId = 5,
            OrderDate = new DateTime(2011, 4, 16),
            SubTotal = 100m,
            TaxAmt = 5m,
            Freight = 1m,
            TotalDue = 106m,
            ModifiedDate = StandardModifiedDate
        });
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(5002, TestContext.Current.CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.ApprovingEmployeeFullName.Should().Be("Unknown employee");
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_ZeroLineItems_ReturnsEmptyListAndDueDateFallsBackToOrderDate()
    {
        // Arrange
        SeedPurchaseOrderWithEmployee(6001, status: 1, employeeId: 6001);
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(6001, TestContext.Current.CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.LineItems.Should().BeEmpty();
        result.DueDate.Should().Be(result.OrderDate);
    }

    [Fact]
    public async Task GetPurchaseOrderDetailAsync_MultipleLineItems_DueDateIsMinimumOfLineItemDueDates()
    {
        // Arrange — regression test for the DueDate-as-MIN decision.
        SeedPurchaseOrderWithEmployee(7001, status: 1, employeeId: 7001);
        SeedPurchaseOrderDetail(7001, purchaseOrderDetailId: 1, dueDate: new DateTime(2011, 8, 20));
        SeedPurchaseOrderDetail(7001, purchaseOrderDetailId: 2, dueDate: new DateTime(2011, 8, 13));
        SeedPurchaseOrderDetail(7001, purchaseOrderDetailId: 3, dueDate: new DateTime(2011, 8, 27));
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await _sut.GetPurchaseOrderDetailAsync(7001, TestContext.Current.CancellationToken);

        // Assert — the earliest of the three due dates wins.
        result.Should().NotBeNull();
        result!.DueDate.Should().Be(new DateTime(2011, 8, 13));
        result.LineItems.Should().HaveCount(3);
    }

    private void SeedSearchOrder(
        int purchaseOrderId,
        (short Ordered, decimal Received, decimal Rejected)[] lines,
        int vendorId = 1650,
        byte status = 4,
        DateTime? orderDate = null)
    {
        SeedVendorAndShipMethod();

        DbContext.PurchaseOrderHeaders.Add(new PurchaseOrderHeader
        {
            PurchaseOrderId = purchaseOrderId,
            Status = status,
            VendorId = vendorId,
            ShipMethodId = 5,
            OrderDate = orderDate ?? new DateTime(2014, 1, 1),
            ModifiedDate = StandardModifiedDate
        });

        for (var i = 0; i < lines.Length; i++)
        {
            DbContext.Add(new PurchaseOrderDetail
            {
                PurchaseOrderId = purchaseOrderId,
                PurchaseOrderDetailId = purchaseOrderId * 10 + i,
                DueDate = new DateTime(2014, 2, 1),
                OrderQty = lines[i].Ordered,
                ReceivedQty = lines[i].Received,
                RejectedQty = lines[i].Rejected,
                ProductId = 4,
                ModifiedDate = StandardModifiedDate
            });
        }
    }

    private async Task<(IReadOnlyList<PurchaseOrderReceiptSummaryModel> Results, int TotalCount)> SearchAsync(
        PurchaseOrderParameter parameters)
    {
        await DbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return await _sut.SearchPurchaseOrdersAsync(parameters, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("none", new[] { 1, 7 })]
    [InlineData("partial", new[] { 2, 3, 6 })]
    [InlineData("complete", new[] { 4, 5 })]
    public async Task SearchPurchaseOrdersAsync_receipt_status_returns_only_its_own_orders(
        string receiptStatus,
        int[] expected)
    {
        SeedSearchOrder(1, [(10, 0, 0)]);
        SeedSearchOrder(2, [(10, 10, 0), (10, 0, 0)]);
        SeedSearchOrder(3, [(10, 9, 0)]);
        SeedSearchOrder(4, [(10, 10, 0)]);
        SeedSearchOrder(5, [(10, 12, 0)]);
        SeedSearchOrder(6, [(10, 15, 0), (10, 5, 0)]);
        SeedSearchOrder(7, []);

        var (results, totalCount) = await SearchAsync(new PurchaseOrderParameter { ReceiptStatus = receiptStatus });

        results.Select(x => x.PurchaseOrderId).Should().BeEquivalentTo(expected);
        totalCount.Should().Be(expected.Length);
    }

    [Fact]
    public async Task SearchPurchaseOrdersAsync_sums_lines_without_letting_extra_units_hide_a_shortage()
    {
        SeedSearchOrder(1, [(10, 15, 1), (10, 4, 2)]);

        var (results, _) = await SearchAsync(new PurchaseOrderParameter());

        var order = results.Should().ContainSingle().Subject;
        order.OrderQty.Should().Be(20);
        order.ReceivedQty.Should().Be(19);
        order.RejectedQty.Should().Be(3);
        order.ShortQty.Should().Be(6);
        order.VendorName.Should().Be("American Bicycles and Wheels");
        order.StatusLabel.Should().Be("Complete");
    }

    [Fact]
    public async Task SearchPurchaseOrdersAsync_does_not_count_rejected_units_as_short()
    {
        SeedSearchOrder(1, [(10, 10, 2)]);

        var (results, _) = await SearchAsync(new PurchaseOrderParameter());

        results[0].RejectedQty.Should().Be(2);
        results[0].ShortQty.Should().Be(0);
    }

    [Fact]
    public async Task SearchPurchaseOrdersAsync_combines_every_filter()
    {
        DbContext.Vendors.Add(new Vendor
        {
            BusinessEntityId = 1651,
            AccountNumber = "OTHER0001",
            Name = "Other Vendor",
            ModifiedDate = StandardModifiedDate
        });
        var inRange = new DateTime(2014, 6, 15);
        SeedSearchOrder(1, [(10, 5, 0)], status: 1, orderDate: inRange);
        SeedSearchOrder(2, [(10, 5, 0)], vendorId: 1651, status: 1, orderDate: inRange);
        SeedSearchOrder(3, [(10, 5, 0)], status: 2, orderDate: inRange);
        SeedSearchOrder(4, [(10, 5, 0)], status: 1, orderDate: new DateTime(2014, 5, 31));
        SeedSearchOrder(5, [(10, 5, 0)], status: 1, orderDate: new DateTime(2014, 7, 1));
        SeedSearchOrder(6, [(10, 10, 0)], status: 1, orderDate: inRange);

        var (results, totalCount) = await SearchAsync(new PurchaseOrderParameter
        {
            VendorId = 1650,
            Status = 1,
            StartDate = new DateOnly(2014, 6, 1),
            EndDate = new DateOnly(2014, 6, 30),
            ReceiptStatus = "partial"
        });

        results.Select(x => x.PurchaseOrderId).Should().Equal(1);
        totalCount.Should().Be(1);
    }

    [Fact]
    public async Task SearchPurchaseOrdersAsync_end_date_includes_the_whole_day()
    {
        SeedSearchOrder(1, [], orderDate: new DateTime(2014, 6, 30, 23, 59, 0));
        SeedSearchOrder(2, [], orderDate: new DateTime(2014, 7, 1));

        var (results, _) = await SearchAsync(new PurchaseOrderParameter { EndDate = new DateOnly(2014, 6, 30) });

        results.Select(x => x.PurchaseOrderId).Should().Equal(1);
    }

    [Fact]
    public async Task SearchPurchaseOrdersAsync_pages_newest_first_and_breaks_date_ties_by_id()
    {
        SeedSearchOrder(1, [], orderDate: new DateTime(2014, 1, 1));
        SeedSearchOrder(2, [], orderDate: new DateTime(2014, 3, 1));
        SeedSearchOrder(3, [], orderDate: new DateTime(2014, 2, 1));
        SeedSearchOrder(4, [], orderDate: new DateTime(2014, 2, 1));

        var (results, totalCount) = await SearchAsync(new PurchaseOrderParameter { PageNumber = 2, PageSize = 2 });

        results.Select(x => x.PurchaseOrderId).Should().Equal(3, 1);
        totalCount.Should().Be(4);
    }
}
