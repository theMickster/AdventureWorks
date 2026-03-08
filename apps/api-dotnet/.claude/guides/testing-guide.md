# Testing Guide

## Test Structure

```
tests/
├── AdventureWorks.UnitTests/         # xUnit unit tests
│   ├── Application/
│   │   ├── Features/                 # Handler tests (mocked repos)
│   │   │   └── {Domain}/             # Commands/, Queries/, Validators/
│   │   └── Exceptions/
│   ├── API/
│   │   └── Controllers/v1/           # Controller tests (mocked MediatR)
│   ├── Domain/
│   │   └── Profiles/                 # AutoMapper profile tests
│   ├── Persistence/
│   │   └── Repositories/             # Repository tests (in-memory DB)
│   ├── Common/                       # Utility/helper tests
│   └── Setup/                        # Base classes, fixtures, Fakes/
│
├── AdventureWorks.IntegrationTests/  # In-process HTTP integration tests
│   ├── Setup/                        # Factory, auth handler, seeder, base class
│   ├── AuthGate/                     # Auth gate tests (401/200/201)
│   ├── Middleware/                   # CorrelationId + ExceptionHandler middleware tests
│   └── Endpoints/                    # Per-endpoint HTTP tests, health check, version
│
└── AdventureWorks.Test.Common/       # Shared test utilities
    ├── Extensions/                   # Test helper extensions
    ├── Setup/                        # TestBase
    └── Utilities/                    # StringGenerator
```

---

## Handler Test Template

```csharp
public sealed class CreateStoreCommandHandlerTests : UnitTestBase
{
    private readonly IMapper _mapper;
    private readonly Mock<IStoreRepository> _mockStoreRepository = new();
    private readonly Mock<IValidator<StoreCreateModel>> _mockValidator = new();
    private readonly Mock<IPublisher> _mockPublisher = new();
    private CreateStoreCommandHandler _sut;

    public CreateStoreCommandHandlerTests()
    {
        _mapper = SharedMapper;
        _sut = new CreateStoreCommandHandler(_mapper, _mockStoreRepository.Object, _mockValidator.Object, _mockPublisher.Object);
    }

    [Fact]
    public async Task Handle_returns_success()
    {
        // Arrange
        var command = new CreateStoreCommand
        {
            Model = new StoreCreateModel { Name = "Contoso Store", SalesPersonId = 42 },
            ModifiedDate = DefaultAuditDate,
            RowGuid = Guid.NewGuid()
        };

        _mockValidator.Setup(x => x.ValidateAsync(It.IsAny<StoreCreateModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult { Errors = [] });

        _mockStoreRepository.Setup(x => x.AddAsync(It.IsAny<StoreEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoreEntity { BusinessEntityId = 1234, Name = "Contoso Store" });

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Should().Be(1234);
    }

    [Fact]
    public async Task Handle_throws_validation_exception()
    {
        // Arrange
        var command = new CreateStoreCommand
        {
            Model = new StoreCreateModel { Name = "   ", SalesPersonId = 123 }, // Invalid
            ModifiedDate = DefaultAuditDate,
            RowGuid = Guid.NewGuid()
        };

        var validator = new FakeFailureValidator<StoreCreateModel>("Name", "Store name is required");
        _sut = new CreateStoreCommandHandler(_mapper, _mockStoreRepository.Object, validator, _mockPublisher.Object);

        // Act
        var act = async () => await _sut.Handle(command, CancellationToken.None);

        // Assert
        var exceptionAssertion = await act.Should().ThrowAsync<ValidationException>();
        exceptionAssertion.Which.Errors.Count(x => x.ErrorMessage == "Store name is required").Should().Be(1);
    }
}
```

### Key Points for Handler Tests

- Inherit from `UnitTestBase` for common test fixtures
- Use `Mock<T>` for repository and validator dependencies
- Use `SharedMapper` from `UnitTestBase`, which loads every Application profile
- Test both success and validation failure scenarios
- Use `FakeFailureValidator<T>` for triggering validation errors

---

## Controller Test Template

```csharp
public sealed class CreateStoreControllerTests
{
    private readonly Mock<IMediator> _mockMediator = new();
    private readonly Mock<ILogger<CreateStoreController>> _mockLogger = new();
    private CreateStoreController _sut;

    public CreateStoreControllerTests()
    {
        _sut = new CreateStoreController(_mockLogger.Object, _mockMediator.Object)
        {
            // PostAsync reads HttpContext.User
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task PostAsync_returns_created_result()
    {
        // Arrange
        var inputModel = new StoreCreateModel { Name = "Test Store", SalesPersonId = 1 };
        var expectedModel = new StoreModel { Id = 123, Name = "Test Store", SalesPersonId = 1 };

        _mockMediator.Setup(x => x.Send(It.IsAny<CreateStoreCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(123);

        _mockMediator.Setup(x => x.Send(It.IsAny<ReadStoreQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedModel);

        // Act
        var result = await _sut.PostAsync(inputModel);

        // Assert
        result.Should().BeOfType<CreatedAtRouteResult>();
        var createdResult = (CreatedAtRouteResult)result;
        createdResult.Value.Should().BeEquivalentTo(expectedModel);
    }

    [Fact]
    public async Task PostAsync_returns_bad_request_when_model_null()
    {
        // Act
        var result = await _sut.PostAsync(null);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
```

### Key Points for Controller Tests

- Mock `IMediator` to control command/query responses
- Mock `ILogger<T>` (usually not verified, just provided)
- Set `ControllerContext` when the action reads `HttpContext`
- Test expected HTTP result types (`CreatedAtRouteResult`, `OkObjectResult`, `BadRequestObjectResult`)
- Verify response values match expected models

---

## Validator Test Template

```csharp
public sealed class CreateStoreValidatorTests : UnitTestBase
{
    private readonly Mock<ISalesPersonRepository> _mockSalesPersonRepository = new();
    private readonly CreateStoreValidator _sut;

    public CreateStoreValidatorTests()
    {
        _sut = new CreateStoreValidator(_mockSalesPersonRepository.Object);
    }

    [Fact]
    public async Task Validation_succeeds_with_valid_model()
    {
        var model = new StoreCreateModel { Name = "Valid Store Name" };

        var result = await _sut.ValidateAsync(model, TestContext.Current.CancellationToken);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Validation_fails_when_name_empty(string invalidName)
    {
        var model = new StoreCreateModel { Name = invalidName };

        var result = await _sut.ValidateAsync(model, TestContext.Current.CancellationToken);

        result.Errors.Should().Contain(x => x.ErrorCode == "Rule-01");
    }

    [Fact]
    public async Task Validation_fails_when_name_exceeds_max_length()
    {
        var model = new StoreCreateModel { Name = new string('A', 51) }; // limit is 50

        var result = await _sut.ValidateAsync(model, TestContext.Current.CancellationToken);

        result.Errors.Should().Contain(x => x.ErrorCode == "Rule-02");
    }

    [Fact]
    public async Task Validation_fails_when_sales_person_does_not_exist()
    {
        // The unconfigured mock returns false from ExistsAsync
        var model = new StoreCreateModel { Name = "Valid Store Name", SalesPersonId = 1 };

        var result = await _sut.ValidateAsync(model, TestContext.Current.CancellationToken);

        result.Errors.Should().Contain(x => x.ErrorCode == "Rule-03");
    }
}
```

### Key Points for Validator Tests

- Instantiate validators directly and mock any repository the constructor takes
- Use `[Theory]` with `[InlineData]` for testing multiple invalid inputs
- Verify `IsValid` and check for specific error codes
- Test boundary conditions (max length, zero/negative IDs)

---

## Repository Tests

Inherit from `PersistenceUnitTestBase`, which provides a fresh InMemory `DbContext` per test. See `WorkOrderRepositoryTests`.

- For an entity with no `DbSet` property, use `DbContext.Set<T>()`
- InMemory does not prove that a query translates to SQL. Run new query shapes against SQL Server.

---

## Running Tests

The repo runs tests on Microsoft.Testing.Platform (`global.json`), which rejects VSTest options such as `--collect` and `--logger`.

```bash
cd apps/api-dotnet

# All tests
dotnet test

# One test project
dotnet test --project tests/AdventureWorks.UnitTests
dotnet test --project tests/AdventureWorks.IntegrationTests

# Filter by class or method. Name the project, or the run exits 8 because the other project matches nothing.
dotnet test --project tests/AdventureWorks.UnitTests --filter-class "*CreateStoreCommandHandlerTests"
dotnet test --project tests/AdventureWorks.UnitTests --filter-method "*Handle_publishes_notification*"
```

A successful run reports a non-zero `total`. Test collections do not need a parallelism flag: `xunit.runner.json` turns it off for unit tests, and the integration tests share one collection.

Code coverage has no working command here: `--coverage` needs the `Microsoft.Testing.Extensions.CodeCoverage` package, which the test projects do not reference.

---

## Integration Tests

Integration tests live in `AdventureWorks.IntegrationTests` and verify the assembled HTTP pipeline (middleware ordering, routing, `[Authorize]` gates, and error serialization), which unit tests cannot observe.

### When to write integration tests vs. unit tests

- **Unit test**: handler logic, validator rules, AutoMapper profiles, repository queries.
- **Integration test**: middleware behavior (correlation ID, exception handling), auth gate (401 vs 200), health/version endpoints, end-to-end HTTP contract.

### Key types

| Type | Purpose |
|------|---------|
| `CustomWebApplicationFactory` | Replaces SQL Server with EF Core InMemory; replaces JWT Bearer with `TestAuthHandler`. One instance shared per xUnit collection via `ICollectionFixture<T>`. |
| `IntegrationTestBase` | Base class for all integration test classes. Provides `CreateAuthenticatedClient()`, `CreateClientWithRoles()`, `CreateAnonymousClient()`, `SeedAsync()`, and `DeserializeAsync<T>()`. |
| `TestAuthHandler` | Returns `AuthenticateResult.Success` for normal requests. The caller has the Admin role unless the `X-Test-Roles` header lists other roles (`CreateClientWithRoles()` sets it; no arguments means no role). Returns `AuthenticateResult.NoResult` when the `X-Test-Anonymous` header is present, causing `[Authorize]` to emit 401. |
| `TestDataSeeder` | Seeds baseline entities into the InMemory DB at factory startup, including a store (ID 292) and a person (ID 1001). IDs are in `TestConstants`. |

All integration tests share one database, so seed IDs that no other test uses.

### Integration test template

```csharp
public sealed class MyFeatureTests : IntegrationTestBase
{
    public MyFeatureTests(CustomWebApplicationFactory factory) : base(factory) { }

    [Fact]
    public async Task Get_Authenticated_Returns200()
    {
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync("/api/v1.0/stores/292", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Get_Anonymous_Returns401()
    {
        var client = CreateAnonymousClient();

        var response = await client.GetAsync("/api/v1.0/stores/292", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

---

## Test Environment

| Component | Tool/Library | Purpose |
|-----------|--------------|---------|
| Test Framework | xUnit | `[Fact]` and `[Theory]` attributes |
| Mocking | Moq 4.x | Repository/service mocks |
| Assertions | FluentAssertions | Readable test assertions |
| In-Memory DB | EF Core In-Memory | Repository integration tests + integration test host |
| Test Fixtures | `UnitTestBase` | Common test data (`DefaultAuditDate`) for unit tests |
| Integration Host | `WebApplicationFactory<Program>` | In-process HTTP server for integration tests |

**Code Coverage Target**: 80%+ for handlers, validators, and critical business logic
