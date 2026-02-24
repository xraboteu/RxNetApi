namespace RxNetApi.Application;

/// <summary>Déclenche un refresh complet de l'état.</summary>
public interface IAdminRefreshTrigger
{
    void TriggerRefresh();
}
