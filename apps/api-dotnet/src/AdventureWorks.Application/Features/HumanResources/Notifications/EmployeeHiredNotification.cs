using MediatR;

namespace AdventureWorks.Application.Features.HumanResources.Notifications;

/// <summary>
/// Published after an employee is hired, so that other services can be told.
/// </summary>
public sealed class EmployeeHiredNotification : INotification
{
    public required int EmployeeId { get; init; }

    /// <summary>
    /// Department the employee joins.
    /// </summary>
    public required short DepartmentId { get; init; }

    /// <summary>
    /// Effective hire date.
    /// </summary>
    public required DateTime HireDate { get; init; }

    public required DateTime OccurredAt { get; init; }
}
