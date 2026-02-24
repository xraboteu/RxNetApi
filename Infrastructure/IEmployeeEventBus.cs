using RxNetApi.Domain;

namespace RxNetApi.Infrastructure;

/// <summary>Bus d'événements employés.</summary>
public interface IEmployeeEventBus
{
    IObservable<EmployeeEvent> Events { get; }
    void Publish(EmployeeEvent evt);
}
