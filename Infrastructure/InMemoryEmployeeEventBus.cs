using System.Reactive.Subjects;
using RxNetApi.Domain;

namespace RxNetApi.Infrastructure;

/// <summary>Bus en mémoire basé sur Subject.</summary>
public sealed class InMemoryEmployeeEventBus : IEmployeeEventBus
{
    private readonly Subject<EmployeeEvent> _subject = new();

    public IObservable<EmployeeEvent> Events => _subject;

    public void Publish(EmployeeEvent evt) => _subject.OnNext(evt);
}
