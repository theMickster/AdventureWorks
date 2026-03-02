using MediatR;

namespace AdventureWorks.Application.Features.HumanResources.Notifications;

/// <summary>
/// Published after an employee is terminated, so that other services can be told.
/// </summary>
public sealed class EmployeeTerminatedNotification : INotification
{
    public required int EmployeeId { get; init; }

    /// <summary>
    /// Department the employee leaves.
    /// </summary>
    public required short DepartmentId { get; init; }

    /// <summary>
    /// Effective termination date.
    /// </summary>
    public required DateTime TerminationDate { get; init; }

    public required DateTime OccurredAt { get; init; }
}
