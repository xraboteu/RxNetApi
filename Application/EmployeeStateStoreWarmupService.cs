namespace RxNetApi.Application;

/// <summary>Déclenche un refresh complet au démarrage de l'application.</summary>
public sealed class EmployeeStateStoreWarmupService : IHostedService
{
    private readonly IAdminRefreshTrigger _trigger;

    public EmployeeStateStoreWarmupService(IAdminRefreshTrigger trigger)
    {
        _trigger = trigger;
    }

    public Task StartAsync(CancellationToken ct)
    {
        _trigger.TriggerRefresh();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
