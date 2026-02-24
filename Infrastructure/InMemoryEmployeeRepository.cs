using Microsoft.Extensions.Options;
using RxNetApi.Domain;

namespace RxNetApi.Infrastructure;

/// <summary>Référentiel en mémoire avec I/O simulée et échecs aléatoires optionnels.</summary>
public sealed class InMemoryEmployeeRepository : IEmployeeRepository
{
    private static readonly Employee[] DemoEmployees =
    [
        new Employee(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Alice", "IT"),
        new Employee(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Bob", "HR"),
        new Employee(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Charlie", "Sales")
    ];

    private readonly EmployeeRepositoryOptions _options;

    public InMemoryEmployeeRepository(IOptions<EmployeeRepositoryOptions>? options = null)
    {
        _options = options?.Value ?? new EmployeeRepositoryOptions();
    }

    public async Task<IReadOnlyList<Employee>> FetchAllAsync(CancellationToken ct = default)
    {
        await Task.Delay(100, ct); // Simule I/O

        if (_options.FailRandomly && Random.Shared.NextDouble() < 0.1)
            throw new InvalidOperationException("Simulated repository failure");

        return DemoEmployees;
    }
}

/// <summary>Options du repository.</summary>
public sealed class EmployeeRepositoryOptions
{
    public const string SectionName = "EmployeeRepository";
    public bool FailRandomly { get; set; }
}
