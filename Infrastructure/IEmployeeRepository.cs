using RxNetApi.Domain;

namespace RxNetApi.Infrastructure;

/// <summary>Référentiel employés (lecture complète).</summary>
public interface IEmployeeRepository
{
    Task<IReadOnlyList<Employee>> FetchAllAsync(CancellationToken ct = default);
}
