using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.Domain.Entities.Production;
using AdventureWorks.Domain.Entities.Purchasing;
using AdventureWorks.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Application.PersistenceContracts.DbContext;

public interface IAdventureWorksDbContext
{
    DbSet<Product> Products { get; set; }

    DbSet<ProductReview> ProductReviews { get; set; }

    DbSet<ProductCategory> ProductCategories { get; set; }

    DbSet<ProductCostHistory> ProductCostHistories { get; set; }

    DbSet<ProductInventory> ProductInventories { get; set; }

    DbSet<ProductListPriceHistory> ProductListPriceHistories { get; set; }

    DbSet<ProductModel> ProductModels { get; set; }

    DbSet<ProductPhoto> ProductPhotos { get; set; }

    DbSet<ProductProductPhoto> ProductProductPhotos { get; set; }

    DbSet<ProductSubcategory> ProductSubcategories { get; set; }

    DbSet<AddressEntity> Addresses { get; set; }

    DbSet<AddressTypeEntity> AddressTypes { get; set; }

    DbSet<BusinessEntity> BusinessEntities { get; set; }

    DbSet<BusinessEntityContactEntity> BusinessEntityContacts { get; set; }

    DbSet<BusinessEntityAddressEntity> BusinessEntityAddresses { get; set; }

    DbSet<CountryRegionEntity> CountryRegions { get; set; }

    DbSet<DepartmentEntity> Departments { get; set; }

    DbSet<EmailAddressEntity> EmailAddresses { get; set; }

    DbSet<EmployeeDepartmentHistory> EmployeeDepartmentHistories { get; set; }

    DbSet<EmployeePayHistory> EmployeePayHistories { get; set; }

    DbSet<EmployeeEntity> Employees { get; set; }

    DbSet<PersonEntity> Persons { get; set; }

    DbSet<PersonPhone> PersonPhones { get; set; }

    DbSet<PhoneNumberTypeEntity> PhoneNumberTypes { get; set; }

    DbSet<SalesPersonEntity> SalesPersons { get; set; }

    DbSet<ShiftEntity> Shifts { get; set; }

    DbSet<SalesTerritoryEntity> SalesTerritories { get; set; }

    DbSet<StateProvinceEntity> StateProvinces { get; set; }

    DbSet<StoreEntity> Stores { get; set; }

    DbSet<StoreSalesPersonHistoryEntity> StoreSalesPersonHistories { get; set; }

    DbSet<WorkOrder> WorkOrders { get; set; }

    DbSet<ScrapReason> ScrapReasons { get; set; }

    DbSet<Vendor> Vendors { get; set; }

    DbSet<PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }

    DbSet<WorkOrderRouting> WorkOrderRoutings { get; set; }

    DbSet<BillOfMaterials> BillsOfMaterials { get; set; }

    DbSet<ProductVendor> ProductVendors { get; set; }

    DbSet<TransactionHistory> TransactionHistories { get; set; }

    DbSet<TransactionHistoryArchive> TransactionHistoryArchives { get; set; }

    DbSet<CurrencyRate> CurrencyRates { get; set; }

    DbSet<SalesTaxRateEntity> SalesTaxRates { get; set; }
}