namespace AdventureWorks.Models.Features.HumanResources;

/// <summary>
/// Model representing an employee for read operations.
/// </summary>
public sealed class EmployeeModel : EmployeeBaseModel, IHrRestrictedModel
{
    /// <summary>
    /// Unique business entity identifier (primary key).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique national identification number (e.g., SSN in US). Null unless the caller has the HR or Admin role.
    /// </summary>
    public required string? NationalIdNumber { get; set; }

    /// <summary>
    /// Network login identification.
    /// </summary>
    public required string LoginId { get; set; }

    /// <summary>
    /// Employee's date of birth. Null unless the caller has the HR or Admin role.
    /// </summary>
    public DateTime? BirthDate { get; set; }

    /// <summary>
    /// Employee's hire date.
    /// </summary>
    public DateTime HireDate { get; set; }

    /// <summary>
    /// Indicates whether the employee is currently employed.
    /// </summary>
    public bool CurrentFlag { get; set; }

    /// <summary>
    /// Number of available vacation hours. Null unless the caller has the HR or Admin role.
    /// </summary>
    public short? VacationHours { get; set; }

    /// <summary>
    /// Number of available sick leave hours. Null unless the caller has the HR or Admin role.
    /// </summary>
    public short? SickLeaveHours { get; set; }

    /// <summary>
    /// Email address for business communications.
    /// </summary>
    public string? EmailAddress { get; set; }

    /// <summary>
    /// Name of the employee's current department, or null if no active department history record exists.
    /// </summary>
    public string? CurrentDepartment { get; set; }

    /// <summary>
    /// Date when the employee record was last modified.
    /// </summary>
    public DateTime ModifiedDate { get; set; }

    /// <inheritdoc/>
    public void RedactHrFields()
    {
        NationalIdNumber = null;
        BirthDate = null;
        MaritalStatus = null;
        Gender = null;
        VacationHours = null;
        SickLeaveHours = null;
    }
}
