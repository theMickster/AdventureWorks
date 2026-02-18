using AdventureWorks.Models.Features.Purchasing;
using AdventureWorks.Models.Features.Sales;

namespace AdventureWorks.UnitTests.Application.Features.Purchasing;

public sealed class VendorContactAndAddressModelTests
{
    [Theory]
    [InlineData(typeof(VendorContactModel), typeof(StoreContactModel))]
    [InlineData(typeof(VendorAddressModel), typeof(StoreAddressModel))]
    public void Vendor_model_has_the_store_models_field_names_with_VendorId_in_place_of_StoreId(
        Type vendorModel,
        Type storeModel)
    {
        var expected = storeModel.GetProperties()
            .Select(x => x.Name == nameof(StoreContactModel.StoreId) ? nameof(VendorContactModel.VendorId) : x.Name);

        vendorModel.GetProperties().Select(x => x.Name).Should().BeEquivalentTo(expected);
    }
}
