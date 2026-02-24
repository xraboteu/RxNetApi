namespace RxNetApi.Domain;

/// <summary>État immuable des employés (snapshot + version).</summary>
public sealed record EmployeeState(
    IReadOnlyDictionary<Guid, Employee> Employees,
    DateTime Version)
{
    public static EmployeeState Empty { get; } = new(
        new Dictionary<Guid, Employee>(),
        DateTime.MinValue);

    /// <summary>Applique un événement et retourne un nouvel état.</summary>
    public EmployeeState ApplyEvent(EmployeeEvent evt)
    {
        return evt switch
        {
            EmployeeUpsertEvent upsert => WithEmployee(upsert.Employee),
            EmployeeDeleteEvent del => WithoutEmployee(del.Id),
            _ => this
        };
    }

    /// <summary>Remplace tout le dictionnaire (refresh complet).</summary>
    public EmployeeState WithEmployees(IEnumerable<Employee> employees)
    {
        var dict = employees.ToDictionary(e => e.Id);
        return this with
        {
            Employees = dict,
            Version = DateTime.UtcNow
        };
    }

    private EmployeeState WithEmployee(Employee emp)
    {
        var dict = new Dictionary<Guid, Employee>(Employees) { [emp.Id] = emp };
        return this with { Employees = dict, Version = DateTime.UtcNow };
    }

    private EmployeeState WithoutEmployee(Guid id)
    {
        var dict = new Dictionary<Guid, Employee>(Employees);
        dict.Remove(id);
        return this with { Employees = dict, Version = DateTime.UtcNow };
    }
}
