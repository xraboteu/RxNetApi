# Rx.NET dans une API Web : modéliser les flux plutôt que les appels

Exemple complet d'une API Web .NET 8 qui maintient un état `Employee` en mémoire via un pipeline Rx.NET (IObservable), alimenté par un bus d'événements, un TTL périodique et un refresh admin manuel.

## Lancer l'API

```bash
dotnet run
```

L'API écoute sur `http://localhost:5221` (ou le port indiqué dans la console).

## Endpoints

| Méthode | Route | Description |
|---------|-------|-------------|
| GET | `/employees` | Snapshot courant des employés |
| GET | `/employees/stream` | SSE : flux des états en temps réel |
| POST | `/admin/refresh` | Déclenche un refresh complet |
| POST | `/admin/events/upsert` | Injecte un événement upsert |
| POST | `/admin/events/delete` | Injecte un événement delete |
| GET | `/health/state` | Version et count (bonus) |

## Commandes curl pour tester

### Snapshot des employés

```bash
curl http://localhost:5221/employees
```

### Health / état

```bash
curl http://localhost:5221/health/state
```

### Refresh manuel

```bash
curl -X POST http://localhost:5221/admin/refresh
```

### Upsert (création/mise à jour)

```bash
curl -X POST http://localhost:5221/admin/events/upsert \
  -H "Content-Type: application/json" \
  -d '{"id":"44444444-4444-4444-4444-444444444444","name":"Diana","department":"IT"}'
```

### Delete

```bash
curl -X POST http://localhost:5221/admin/events/delete \
  -H "Content-Type: application/json" \
  -d '{"id":"44444444-4444-4444-4444-444444444444"}'
```

### SSE (flux temps réel)

```bash
curl -N http://localhost:5221/employees/stream
```

## Exemple de session : SSE + événements

1. **Terminal 1** : Ouvrir le flux SSE et le garder ouvert
   ```bash
   curl -N http://localhost:5221/employees/stream
   ```

2. **Terminal 2** : Poster des événements
   ```bash
   # Upsert
   curl -X POST http://localhost:5221/admin/events/upsert \
     -H "Content-Type: application/json" \
     -d '{"id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","name":"Eve","department":"Sales"}'

   # Delete
   curl -X POST http://localhost:5221/admin/events/delete \
     -H "Content-Type: application/json" \
     -d '{"id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"}'

   # Refresh complet
   curl -X POST http://localhost:5221/admin/refresh
   ```

3. Dans le Terminal 1, vous verrez les états se mettre à jour au fil de l'eau (format `data: {...}\n\n`).

## Configuration

`appsettings.json` :

- `EmployeeStore:TtlSeconds` : intervalle de refresh périodique (défaut : 30)
- `EmployeeRepository:FailRandomly` : simule des échecs aléatoires (démo, défaut : false)
