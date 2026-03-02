namespace AdventureWorks.API.Messaging;

/// <summary>
/// Fields every domain event carries. Matches <c>DomainEvent</c> in <c>libs/typescript/event-contracts</c>.
/// </summary>
public abstract record DomainEvent
{
    public required string CorrelationId { get; init; }

    public required DateTime OccurredAt { get; init; }
}

/// <summary>
/// Matches <c>EmployeeHiredEvent</c> in <c>libs/typescript/event-contracts</c>.
/// </summary>
public sealed record EmployeeHiredEvent : DomainEvent
{
    public required int EmployeeId { get; init; }

    public required short DepartmentId { get; init; }

    public required DateOnly HireDate { get; init; }
}

/// <summary>
/// Matches <c>EmployeeTerminatedEvent</c> in <c>libs/typescript/event-contracts</c>.
/// </summary>
public sealed record EmployeeTerminatedEvent : DomainEvent
{
    public required int EmployeeId { get; init; }

    public required short DepartmentId { get; init; }

    public required DateOnly TerminationDate { get; init; }
}
