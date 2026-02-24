namespace RxNetApi.Domain;

/// <summary>Événement du bus employés.</summary>
public abstract record EmployeeEvent;

/// <summary>Création ou mise à jour d'un employé.</summary>
public sealed record EmployeeUpsertEvent(Employee Employee) : EmployeeEvent;

/// <summary>Suppression d'un employé.</summary>
public sealed record EmployeeDeleteEvent(Guid Id) : EmployeeEvent;
