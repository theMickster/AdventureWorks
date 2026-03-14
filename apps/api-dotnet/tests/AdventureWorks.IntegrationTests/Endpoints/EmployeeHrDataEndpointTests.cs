using AdventureWorks.Common.Constants;
using AdventureWorks.Domain.Entities.HumanResources;
using AdventureWorks.Domain.Entities.Person;
using AdventureWorks.IntegrationTests.Setup;
using AdventureWorks.Models.Features.HumanResources;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace AdventureWorks.IntegrationTests.Endpoints;

/// <summary>
/// Verifies that pay history and personal HR fields reach only callers with the HR or Admin role.
/// </summary>
public sealed class EmployeeHrDataEndpointTests(CustomWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string EmployeesRoute = "/api/v1.0/employees";

    public static TheoryData<string[]> NonHrRoles => new()
    {
        new[] { AuthorizationConstants.SalesRole },
        new[] { AuthorizationConstants.BuyerRole },
        new[] { AuthorizationConstants.ProductionRole },
        Array.Empty<string>()
    };

    [Theory]
    [InlineData(AuthorizationConstants.HrRole)]
    [InlineData(AuthorizationConstants.AdminRole)]
    public async Task GetEmployee_HrOrAdmin_ReturnsHrFields(string role)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var model = await GetAsync<EmployeeModel>(client, $"{EmployeesRoute}/{seeded.Id}");

        AssertHrFieldsPresent(model, seeded);
    }

    [Theory]
    [MemberData(nameof(NonHrRoles))]
    public async Task GetEmployee_NonHr_RedactsHrFields(string[] roles)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(roles);

        var model = await GetAsync<EmployeeModel>(client, $"{EmployeesRoute}/{seeded.Id}");

        AssertHrFieldsRedacted(model);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole, true)]
    [InlineData(AuthorizationConstants.SalesRole, false)]
    public async Task GetEmployeeList_RedactsHrFieldsByRole(string role, bool seesHrFields)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var result = await GetAsync<EmployeeSearchResultModel>(
            client, $"{EmployeesRoute}?orderBy=id&sortOrder=desc&pageSize=50");

        var model = result.Results!.Single(x => x.Id == seeded.Id);
        AssertHrFields(model, seeded, seesHrFields);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole, true)]
    [InlineData(AuthorizationConstants.SalesRole, false)]
    public async Task SearchEmployees_RedactsHrFieldsByRole(string role, bool seesHrFields)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var result = await SearchAsync(client, new { id = seeded.Id });

        var model = result.Results!.Single();
        AssertHrFields(model, seeded, seesHrFields);
    }

    [Fact]
    public async Task SearchEmployees_HrByNationalIdNumber_ReturnsMatch()
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.HrRole);

        var result = await SearchAsync(client, new { nationalIdNumber = seeded.NationalIdNumber });

        result.Results.Should().ContainSingle(x => x.Id == seeded.Id);
    }

    [Fact]
    public async Task SearchEmployees_NonHrByNationalIdNumber_ReturnsNothing()
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);

        var result = await SearchAsync(client, new { nationalIdNumber = seeded.NationalIdNumber }, "?pageNumber=2&pageSize=5");

        result.Results.Should().BeEmpty();
        result.TotalRecords.Should().Be(0);
        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(5);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole, true)]
    [InlineData(AuthorizationConstants.SalesRole, false)]
    public async Task GetLifecycleStatus_RedactsPayAndLeaveByRole(string role, bool seesHrFields)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var model = await GetAsync<EmployeeLifecycleStatusModel>(
            client, $"{EmployeesRoute}/{seeded.Id}/lifecycle/status");

        model.FullName.Should().Be("Hr Fields");
        model.CurrentPayRate.Should().Be(seesHrFields ? 42.5m : null);
        model.PayRateEffectiveDate.HasValue.Should().Be(seesHrFields);
        model.VacationHoursBalance.Should().Be(seesHrFields ? (short)20 : null);
        model.SickLeaveHoursBalance.Should().Be(seesHrFields ? (short)10 : null);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole, HttpStatusCode.OK)]
    [InlineData(AuthorizationConstants.AdminRole, HttpStatusCode.OK)]
    [InlineData(AuthorizationConstants.SalesRole, HttpStatusCode.Forbidden)]
    public async Task GetPayHistory_RequiresHrRole(string role, HttpStatusCode expected)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var response = await client.GetAsync(
            $"{EmployeesRoute}/{seeded.Id}/pay-history", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task GetPayHistory_Anonymous_Returns401()
    {
        var client = CreateAnonymousClient();

        var response = await client.GetAsync($"{EmployeesRoute}/1/pay-history", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole, true)]
    [InlineData(AuthorizationConstants.SalesRole, false)]
    public async Task GetAggregates_ReturnsPayBandsOnlyForHr(string role, bool seesPayBands)
    {
        await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var model = await GetAsync<EmployeeAggregatesModel>(client, $"{EmployeesRoute}/aggregates");

        model.ActiveEmployeeCount.Should().BeGreaterThan(0);
        model.DepartmentHeadcounts.Should().NotBeEmpty();
        if (seesPayBands)
        {
            model.PayBandSummary.Should().NotBeEmpty();
        }
        else
        {
            model.PayBandSummary.Should().BeNull();
        }
    }

    [Theory]
    [MemberData(nameof(NonHrRoles))]
    public async Task PutEmployee_NonHr_Returns403(string[] roles)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(roles);

        var response = await PutAsync(client, seeded.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("copy", "/gender")]
    [InlineData("copy", "/maritalStatus")]
    [InlineData("test", "/gender")]
    [InlineData("test", "/maritalStatus")]
    public async Task PatchEmployee_NonHr_Returns403AndChangesNothing(string operation, string field)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(AuthorizationConstants.SalesRole);
        var patch = operation == "copy"
            ? $$"""[{ "op": "copy", "from": "{{field}}", "path": "/middleName" }]"""
            : $$"""[{ "op": "test", "path": "{{field}}", "value": "X" }]""";

        var response = await PatchAsync(client, seeded.Id, patch);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var person = await GetAsync<EmployeeModel>(CreateAuthenticatedClient(), $"{EmployeesRoute}/{seeded.Id}");
        person.MiddleName.Should().BeEmpty();
    }

    [Theory]
    [InlineData(AuthorizationConstants.HrRole)]
    [InlineData(AuthorizationConstants.AdminRole)]
    public async Task PutAndPatchEmployee_HrOrAdmin_Returns200(string role)
    {
        var seeded = await SeedEmployeeAsync();
        var client = CreateClientWithRoles(role);

        var put = await PutAsync(client, seeded.Id);
        var patch = await PatchAsync(
            client, seeded.Id, """[{ "op": "replace", "path": "/middleName", "value": "Q" }]""");

        put.StatusCode.Should().Be(HttpStatusCode.OK);
        patch.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, int id) =>
        client.PutAsJsonAsync(
            $"{EmployeesRoute}/{id}",
            new EmployeeUpdateModel
            {
                Id = id,
                FirstName = "Hr",
                LastName = "Fields",
                JobTitle = "Engineer",
                MaritalStatus = "S",
                Gender = "F"
            },
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PatchAsync(HttpClient client, int id, string patch) =>
        client.PatchAsync(
            $"{EmployeesRoute}/{id}",
            new StringContent(patch, Encoding.UTF8, "application/json-patch+json"),
            TestContext.Current.CancellationToken);

    private static void AssertHrFields(EmployeeModel model, SeededEmployee seeded, bool present)
    {
        if (present)
        {
            AssertHrFieldsPresent(model, seeded);
        }
        else
        {
            AssertHrFieldsRedacted(model);
        }
    }

    private static void AssertHrFieldsPresent(EmployeeModel model, SeededEmployee seeded)
    {
        model.NationalIdNumber.Should().Be(seeded.NationalIdNumber);
        model.BirthDate.Should().NotBeNull();
        model.MaritalStatus.Should().Be("S");
        model.Gender.Should().Be("F");
        model.VacationHours.Should().Be((short)20);
        model.SickLeaveHours.Should().Be((short)10);
    }

    private static void AssertHrFieldsRedacted(EmployeeModel model)
    {
        model.NationalIdNumber.Should().BeNull();
        model.BirthDate.Should().BeNull();
        model.MaritalStatus.Should().BeNull();
        model.Gender.Should().BeNull();
        model.VacationHours.Should().BeNull();
        model.SickLeaveHours.Should().BeNull();
        model.FirstName.Should().Be("Hr");
        model.LastName.Should().Be("Fields");
        model.JobTitle.Should().Be("Engineer");
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string route)
    {
        var response = await client.GetAsync(route, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await DeserializeAsync<T>(response))!;
    }

    private static async Task<EmployeeSearchResultModel> SearchAsync(HttpClient client, object criteria, string query = "")
    {
        var response = await client.PostAsJsonAsync(
            $"{EmployeesRoute}/search{query}", criteria, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await DeserializeAsync<EmployeeSearchResultModel>(response))!;
    }

    private async Task<SeededEmployee> SeedEmployeeAsync()
    {
        var departmentId = (short)Random.Shared.Next(2000, 30000);
        var id = Random.Shared.Next(600000, 900000);
        var nationalIdNumber = $"NID{id}";
        var now = DateTime.UtcNow;

        await SeedAsync(async context =>
        {
            if (!await context.Shifts.AnyAsync(s => s.ShiftId == 1))
            {
                context.Shifts.Add(new ShiftEntity
                {
                    ShiftId = 1,
                    Name = "Day",
                    StartTime = TimeSpan.FromHours(8),
                    EndTime = TimeSpan.FromHours(17),
                    ModifiedDate = now
                });
            }

            context.Departments.Add(new DepartmentEntity
            {
                DepartmentId = departmentId,
                Name = $"HR Data Dept {departmentId}",
                GroupName = "HR Data",
                ModifiedDate = now
            });

            context.BusinessEntities.Add(new BusinessEntity
            {
                BusinessEntityId = id,
                Rowguid = Guid.NewGuid(),
                IsEntraUser = false,
                ModifiedDate = now
            });

            context.Persons.Add(new PersonEntity
            {
                BusinessEntityId = id,
                PersonTypeId = 1,
                NameStyle = false,
                Title = string.Empty,
                FirstName = "Hr",
                MiddleName = string.Empty,
                LastName = "Fields",
                Suffix = string.Empty,
                EmailPromotion = 0,
                AdditionalContactInfo = string.Empty,
                Demographics = string.Empty,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = now
            });

            context.Employees.Add(new EmployeeEntity
            {
                BusinessEntityId = id,
                NationalIdnumber = nationalIdNumber,
                LoginId = $"login{id}",
                JobTitle = "Engineer",
                BirthDate = now.AddYears(-30),
                MaritalStatus = "S",
                Gender = "F",
                HireDate = now.AddYears(-2),
                SalariedFlag = true,
                VacationHours = 20,
                SickLeaveHours = 10,
                CurrentFlag = true,
                Rowguid = Guid.NewGuid(),
                ModifiedDate = now
            });

            context.EmployeeDepartmentHistories.Add(new EmployeeDepartmentHistory
            {
                BusinessEntityId = id,
                DepartmentId = departmentId,
                ShiftId = 1,
                StartDate = now.AddMonths(-6),
                EndDate = null,
                ModifiedDate = now
            });

            context.EmployeePayHistories.Add(new EmployeePayHistory
            {
                BusinessEntityId = id,
                RateChangeDate = now.AddMonths(-6),
                Rate = 42.5m,
                PayFrequency = 2,
                ModifiedDate = now
            });
        });

        return new SeededEmployee(id, nationalIdNumber);
    }

    private sealed record SeededEmployee(int Id, string NationalIdNumber);
}
