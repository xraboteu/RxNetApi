using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.Extensions.Options;
using RxNetApi.Domain;
using RxNetApi.Infrastructure;

namespace RxNetApi.Application;

/// <summary>Construit et maintient le flux d'état Employee via un pipeline Rx.</summary>
public sealed class EmployeeStateStore : IAdminRefreshTrigger
{
    private readonly Subject<Unit> _adminRefreshSubject = new();
    private readonly IObservable<EmployeeState> _stream;
    private readonly object _latestLock = new();
    private EmployeeState _latest;

    public IObservable<EmployeeState> Stream => _stream;
    public EmployeeState Latest { get { lock (_latestLock) return _latest; } }

    public EmployeeStateStore(
        IEmployeeEventBus eventBus,
        IEmployeeRepository repository,
        ILogger<EmployeeStateStore> logger,
        IOptions<EmployeeStoreOptions> options)
    {
        var ttlSeconds = options.Value.TtlSeconds;
        _latest = EmployeeState.Empty;

        // Reducers depuis le bus (événements upsert/delete)
        var busReducers = eventBus.Events
            .Select<EmployeeEvent, Func<EmployeeState, EmployeeState>>(evt => s => s.ApplyEvent(evt));

        // Reducers depuis le TTL (refresh périodique)
        var ttlReducers = Observable.Interval(TimeSpan.FromSeconds(ttlSeconds))
            .SelectMany(_ => CreateRefreshReducer(repository, logger));

        // Reducers depuis l'admin (refresh manuel)
        var adminReducers = _adminRefreshSubject
            .SelectMany(_ => CreateRefreshReducer(repository, logger));

        // Convergence vers un flux homogène de reducers
        var allReducers = Observable.Merge(busReducers, ttlReducers, adminReducers);

        // Pipeline : Scan + Synchronize (thread-safety) + Replay(1) + RefCount
        _stream = allReducers
            .Synchronize()
            .Scan(EmployeeState.Empty, (state, reducer) => reducer(state))
            .Do(s => { lock (_latestLock) _latest = s; })
            .Replay(1)
            .RefCount();

        // Souscription pour maintenir Latest à jour (RefCount garde le stream vivant)
        _stream.Subscribe();
    }

    /// <summary>Crée un reducer de refresh ; en cas d'erreur, émet un reducer identité.</summary>
    private static IObservable<Func<EmployeeState, EmployeeState>> CreateRefreshReducer(
        IEmployeeRepository repository,
        ILogger logger)
    {
        static Func<EmployeeState, EmployeeState> Identity() => s => s;

        return Observable.FromAsync(ct => repository.FetchAllAsync(ct))
            .Select(employees => (Func<EmployeeState, EmployeeState>)(s => s.WithEmployees(employees)))
            .Catch<Func<EmployeeState, EmployeeState>, Exception>(ex =>
            {
                logger.LogWarning(ex, "Refresh failed, keeping current state");
                return Observable.Return(Identity());
            });
    }

    public void TriggerRefresh() => _adminRefreshSubject.OnNext(Unit.Default);
}

/// <summary>Type unitaire pour les signaux sans donnée.</summary>
public sealed record Unit
{
    public static Unit Default { get; } = new();
}

/// <summary>Options du store.</summary>
public sealed class EmployeeStoreOptions
{
    public const string SectionName = "EmployeeStore";
    public int TtlSeconds { get; set; } = 30;
}
