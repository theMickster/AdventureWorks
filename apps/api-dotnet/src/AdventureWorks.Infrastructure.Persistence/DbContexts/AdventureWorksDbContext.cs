using AdventureWorks.Application.PersistenceContracts.DbContext;
using AdventureWorks.Domain.Entities.Dashboard;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AdventureWorks.Infrastructure.Persistence.DbContexts;

public class AdventureWorksDbContext : DbContext, IAdventureWorksDbContext
{
    private readonly ILogger<AdventureWorksDbContext> _logger;

    public AdventureWorksDbContext(DbContextOptions<AdventureWorksDbContext> options) : base(options)
    {
        _logger = new NullLogger<AdventureWorksDbContext>();
    }

    public AdventureWorksDbContext(
        DbContextOptions<AdventureWorksDbContext> options,
        ILoggerFactory factory) : base(options)
    {
        _logger = factory.CreateLogger<AdventureWorksDbContext>();
    }

    public DbSet<Product> Products { get; set; }

    public DbSet<ProductReview> ProductReviews { get; set; }

    public DbSet<ProductCategory> ProductCategories { get; set; }

    public DbSet<ProductCostHistory> ProductCostHistories { get; set; }

    public DbSet<ProductInventory> ProductInventories { get; set; }

    public DbSet<ProductListPriceHistory> ProductListPriceHistories { get; set; }

    public DbSet<ProductModel> ProductModels { get; set; }

    public DbSet<ProductPhoto> ProductPhotos { get; set; }

    public DbSet<ProductProductPhoto> ProductProductPhotos { get; set; }

    public DbSet<ProductSubcategory> ProductSubcategories { get; set; }

    public DbSet<AddressEntity> Addresses { get; set; }

    public DbSet<AddressTypeEntity> AddressTypes { get; set; }

    public DbSet<BusinessEntity> BusinessEntities { get; set; }

    public DbSet<BusinessEntityAddressEntity> BusinessEntityAddresses { get; set; }

    public DbSet<BusinessEntityContactEntity> BusinessEntityContacts { get; set; }

    public DbSet<ContactTypeEntity> ContactTypes { get; set; }

    public DbSet<CountryRegionEntity> CountryRegions { get; set; }

    public DbSet<DepartmentEntity> Departments { get; set; }

    public DbSet<EmailAddressEntity> EmailAddresses { get; set; }

    public DbSet<EmployeeDepartmentHistory> EmployeeDepartmentHistories { get; set; }

    public DbSet<EmployeePayHistory> EmployeePayHistories { get; set; }

    public DbSet<EmployeeEntity> Employees { get; set; }

    public DbSet<PersonEntity> Persons { get; set; }

    public DbSet<PersonCreditCard> PersonCreditCards { get; set; }

    public DbSet<PersonPhone> PersonPhones { get; set; }

    public DbSet<PersonTypeEntity> PersonTypes { get; set; }

    public DbSet<PhoneNumberTypeEntity> PhoneNumberTypes { get; set; }

    public DbSet<SalesPersonEntity> SalesPersons { get; set; }

    public DbSet<SalesOrderHeader> SalesOrderHeaders { get; set; }

    public DbSet<SalesTerritoryEntity> SalesTerritories { get; set; }

    public DbSet<ShiftEntity> Shifts { get; set; }
    public DbSet<StoreEntity> Stores { get; set; }

    public DbSet<StoreSalesPersonHistoryEntity> StoreSalesPersonHistories { get; set; }

    public DbSet<StateProvinceEntity> StateProvinces { get; set; }

    public DbSet<ActivityLogEntity> ActivityLogs { get; set; }

    public DbSet<WorkOrder> WorkOrders { get; set; }

    public DbSet<ScrapReason> ScrapReasons { get; set; }

    public DbSet<Vendor> Vendors { get; set; }

    public DbSet<PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }

    public DbSet<WorkOrderRouting> WorkOrderRoutings { get; set; }

    public DbSet<BillOfMaterials> BillsOfMaterials { get; set; }

    public DbSet<ProductVendor> ProductVendors { get; set; }

    public DbSet<TransactionHistory> TransactionHistories { get; set; }

    public DbSet<TransactionHistoryArchive> TransactionHistoryArchives { get; set; }

    public DbSet<CurrencyRate> CurrencyRates { get; set; }

    public DbSet<SalesTaxRateEntity> SalesTaxRates { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var assemblyWithConfigurations = GetType().Assembly;
        modelBuilder.ApplyConfigurationsFromAssembly(assemblyWithConfigurations);
    }
}