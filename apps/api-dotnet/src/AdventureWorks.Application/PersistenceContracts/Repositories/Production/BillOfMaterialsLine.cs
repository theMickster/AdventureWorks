namespace AdventureWorks.Application.PersistenceContracts.Repositories.Production;

/// <summary>
/// One effective bill of materials row: a component used directly in an assembly.
/// </summary>
public sealed record BillOfMaterialsLine(
    int AssemblyId,
    string AssemblyName,
    int ComponentId,
    string ComponentName,
    decimal PerAssemblyQty,
    string UnitMeasureCode,
    DateTime StartDate,
    DateTime? EndDate);
