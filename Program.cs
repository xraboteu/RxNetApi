using System.Threading.Channels;
using Microsoft.Extensions.Options;
using RxNetApi.Application;
using RxNetApi.Domain;
using RxNetApi.Infrastructure;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Config
builder.Services.Configure<EmployeeStoreOptions>(
    builder.Configuration.GetSection(EmployeeStoreOptions.SectionName));
builder.Services.Configure<EmployeeRepositoryOptions>(
    builder.Configuration.GetSection(EmployeeRepositoryOptions.SectionName));

// DI
builder.Services.AddSingleton<IEmployeeEventBus, InMemoryEmployeeEventBus>();
builder.Services.AddSingleton<IEmployeeRepository, InMemoryEmployeeRepository>();
builder.Services.AddSingleton<EmployeeStateStore>();
builder.Services.AddSingleton<IAdminRefreshTrigger>(sp => sp.GetRequiredService<EmployeeStateStore>());
builder.Services.AddHostedService<EmployeeStateStoreWarmupService>();

var app = builder.Build();

// GET /employees - snapshot courant
app.MapGet("/employees", (EmployeeStateStore store) =>
{
    var employees = store.Latest.Employees.Values;
    return Results.Ok(employees);
});

// GET /employees/stream - SSE
app.MapGet("/employees/stream", async (HttpContext context, EmployeeStateStore store) =>
{
    context.Response.ContentType = "text/event-stream";
    context.Response.Headers.CacheControl = "no-cache";
    await context.Response.Body.FlushAsync();

    var channel = Channel.CreateUnbounded<EmployeeState>();
    using var reg = context.RequestAborted.Register(() => channel.Writer.Complete());
    using var sub = store.Stream.Subscribe(s => channel.Writer.TryWrite(s));

    await foreach (var state in channel.Reader.ReadAllAsync(context.RequestAborted))
    {
        var json = JsonSerializer.Serialize(state);
        await context.Response.WriteAsync($"data: {json}\n\n", context.RequestAborted);
        await context.Response.Body.FlushAsync(context.RequestAborted);
    }
});

// POST /admin/refresh
app.MapPost("/admin/refresh", (IAdminRefreshTrigger trigger) =>
{
    trigger.TriggerRefresh();
    return Results.NoContent();
});

// POST /admin/events/upsert
app.MapPost("/admin/events/upsert", (Employee employee, IEmployeeEventBus bus) =>
{
    bus.Publish(new EmployeeUpsertEvent(employee));
    return Results.NoContent();
});

// POST /admin/events/delete
app.MapPost("/admin/events/delete", (DeleteRequest req, IEmployeeEventBus bus) =>
{
    bus.Publish(new EmployeeDeleteEvent(req.Id));
    return Results.NoContent();
});

// GET /health/state - bonus
app.MapGet("/health/state", (EmployeeStateStore store) =>
{
    var state = store.Latest;
    return Results.Ok(new { version = state.Version, count = state.Employees.Count });
});

app.Run();

file record DeleteRequest(Guid Id);
