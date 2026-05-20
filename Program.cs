using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SLA API Demo",
        Version = "v1",
        Description = "Teaching API that demonstrates SLA plans, SLA response headers, measured compliance, and incident tracking."
    });

    options.OperationFilter<SlaHeaderOperationFilter>();
});

builder.Services.AddSingleton<SlaCatalog>();
builder.Services.AddSingleton<SlaMetrics>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "SLA API Demo Docs";
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "SLA API Demo v1");
});

app.Use(async (context, next) =>
{
    var catalog = context.RequestServices.GetRequiredService<SlaCatalog>();
    var metrics = context.RequestServices.GetRequiredService<SlaMetrics>();
    var policy = catalog.Find(context.Request.Headers["X-SLA-Tier"]);
    var watch = Stopwatch.StartNew();

    context.Response.OnStarting(() =>
    {
        watch.Stop();
        var elapsedMs = watch.ElapsedMilliseconds;
        var isSuccessful = context.Response.StatusCode < StatusCodes.Status500InternalServerError;
        var isCompliant = isSuccessful && elapsedMs <= policy.TargetResponseTimeMs;

        context.Response.Headers["X-SLA-Tier"] = policy.Name;
        context.Response.Headers["X-SLA-Target-Ms"] = policy.TargetResponseTimeMs.ToString();
        context.Response.Headers["X-SLA-Elapsed-Ms"] = elapsedMs.ToString();
        context.Response.Headers["X-SLA-Compliant"] = isCompliant.ToString().ToLowerInvariant();

        metrics.Record(policy.Name, isSuccessful, isCompliant, elapsedMs);
        return Task.CompletedTask;
    });

    await next();
});

app.MapGet("/", () => Results.Redirect("/swagger"))
    .WithName("OpenSwaggerDocs")
    .WithTags("Documentation")
    .WithSummary("Open the interactive API documentation.")
    .WithDescription("Redirects the root URL to Swagger UI so the available APIs can be reviewed and tested from the browser.");

app.MapGet("/api/sla/plans", (SlaCatalog catalog) => catalog.All)
    .WithName("GetSlaPlans")
    .WithTags("SLA")
    .WithSummary("List available SLA plans.")
    .WithDescription("Returns each supported SLA tier, including its availability commitment, target response time, support response, and monthly credit percentage.")
    .Produces<IReadOnlyList<SlaPolicy>>(StatusCodes.Status200OK);

app.MapGet("/api/sla/status", (SlaCatalog catalog, SlaMetrics metrics) =>
{
    var snapshots = catalog.All.Select(policy =>
    {
        var snapshot = metrics.GetSnapshot(policy.Name);
        return new SlaStatus(
            policy.Name,
            policy.AvailabilityTargetPercent,
            policy.TargetResponseTimeMs,
            snapshot.TotalRequests,
            snapshot.SuccessfulRequests,
            snapshot.CompliantRequests,
            snapshot.MeasuredAvailabilityPercent,
            snapshot.MeasuredSlaCompliancePercent,
            snapshot.AverageResponseTimeMs);
    });

    return Results.Ok(snapshots);
})
    .WithName("GetSlaStatus")
    .WithTags("SLA")
    .WithSummary("Get measured SLA status.")
    .WithDescription("Returns in-memory request counters and measured SLA compliance for each tier since the application started.")
    .Produces<IEnumerable<SlaStatus>>(StatusCodes.Status200OK);

app.MapGet("/api/catalog", async (int? delayMs) =>
{
    await SimulateLatency(delayMs, defaultDelayMs: 80);

    return Results.Ok(new[]
    {
        new Product("api-monitoring", "API Monitoring", 29.00m),
        new Product("priority-support", "Priority Support", 99.00m),
        new Product("sla-reporting", "SLA Reporting", 49.00m)
    });
})
    .WithName("GetCatalog")
    .WithTags("Catalog")
    .WithSummary("List demo catalog products.")
    .WithDescription("Returns sample products. Use the optional delayMs query string value to simulate latency and see how SLA response headers change.")
    .Produces<Product[]>(StatusCodes.Status200OK);

app.MapGet("/api/orders/{orderId}", async (string orderId, int? delayMs) =>
{
    await SimulateLatency(delayMs, defaultDelayMs: 120);

    return Results.Ok(new Order(
        orderId,
        "confirmed",
        DateTimeOffset.UtcNow.AddMinutes(15),
        new[] { "api-monitoring", "sla-reporting" }));
})
    .WithName("GetOrder")
    .WithTags("Orders")
    .WithSummary("Get a demo order.")
    .WithDescription("Returns a sample order by ID. Use delayMs to simulate slow processing and X-SLA-Tier to evaluate the response against a specific SLA tier.")
    .Produces<Order>(StatusCodes.Status200OK);

app.MapPost("/api/incidents", (IncidentRequest request, SlaMetrics metrics) =>
{
    var incident = metrics.AddIncident(request.Service, request.Severity, request.Description);
    return Results.Created($"/api/incidents/{incident.Id}", incident);
})
    .WithName("CreateIncident")
    .WithTags("Incidents")
    .WithSummary("Create an SLA incident.")
    .WithDescription("Stores an in-memory incident record for a service and severity. Incidents are demo data and reset when the application restarts.")
    .Accepts<IncidentRequest>("application/json")
    .Produces<Incident>(StatusCodes.Status201Created);

app.MapGet("/api/incidents", (SlaMetrics metrics) => Results.Ok(metrics.GetIncidents()))
    .WithName("GetIncidents")
    .WithTags("Incidents")
    .WithSummary("List recorded incidents.")
    .WithDescription("Returns all incidents created during the current application run.")
    .Produces<IReadOnlyCollection<Incident>>(StatusCodes.Status200OK);

app.Run();

static async Task SimulateLatency(int? requestedDelayMs, int defaultDelayMs)
{
    var delayMs = Math.Clamp(requestedDelayMs ?? defaultDelayMs, 0, 5_000);
    await Task.Delay(delayMs);
}

record SlaPolicy(
    string Name,
    string Description,
    decimal AvailabilityTargetPercent,
    long TargetResponseTimeMs,
    string SupportResponse,
    decimal MonthlyCreditPercent);

record Product(string Id, string Name, decimal MonthlyPrice);

record Order(string Id, string Status, DateTimeOffset EstimatedCompletionUtc, IReadOnlyList<string> Items);

record IncidentRequest(string Service, string Severity, string Description);

record Incident(Guid Id, string Service, string Severity, string Description, DateTimeOffset CreatedUtc);

record SlaStatus(
    string Tier,
    decimal AvailabilityTargetPercent,
    long TargetResponseTimeMs,
    long TotalRequests,
    long SuccessfulRequests,
    long CompliantRequests,
    decimal MeasuredAvailabilityPercent,
    decimal MeasuredSlaCompliancePercent,
    decimal AverageResponseTimeMs);

class SlaCatalog
{
    public IReadOnlyList<SlaPolicy> All { get; } =
    [
        new("standard", "Default API access for normal business workflows.", 99.5m, 500, "Next business day", 5),
        new("premium", "Higher commitment for customer-facing integrations.", 99.9m, 250, "4 business hours", 10),
        new("critical", "Highest commitment for revenue-critical integrations.", 99.95m, 150, "1 hour", 25)
    ];

    public SlaPolicy Find(string? requestedTier)
    {
        return All.FirstOrDefault(policy =>
            string.Equals(policy.Name, requestedTier, StringComparison.OrdinalIgnoreCase)) ?? All[0];
    }
}

class SlaMetrics
{
    private readonly ConcurrentDictionary<string, SlaCounter> _counters = new();
    private readonly ConcurrentQueue<Incident> _incidents = new();

    public void Record(string tier, bool isSuccessful, bool isCompliant, long elapsedMs)
    {
        var counter = _counters.GetOrAdd(tier, _ => new SlaCounter());
        counter.Record(isSuccessful, isCompliant, elapsedMs);
    }

    public SlaSnapshot GetSnapshot(string tier)
    {
        return _counters.TryGetValue(tier, out var counter) ? counter.ToSnapshot() : SlaSnapshot.Empty;
    }

    public Incident AddIncident(string service, string severity, string description)
    {
        var incident = new Incident(Guid.NewGuid(), service, severity, description, DateTimeOffset.UtcNow);
        _incidents.Enqueue(incident);
        return incident;
    }

    public IReadOnlyCollection<Incident> GetIncidents() => _incidents.ToArray();
}

class SlaCounter
{
    private long _totalRequests;
    private long _successfulRequests;
    private long _compliantRequests;
    private long _totalElapsedMs;

    public void Record(bool isSuccessful, bool isCompliant, long elapsedMs)
    {
        Interlocked.Increment(ref _totalRequests);
        Interlocked.Add(ref _totalElapsedMs, elapsedMs);

        if (isSuccessful)
        {
            Interlocked.Increment(ref _successfulRequests);
        }

        if (isCompliant)
        {
            Interlocked.Increment(ref _compliantRequests);
        }
    }

    public SlaSnapshot ToSnapshot()
    {
        var totalRequests = Interlocked.Read(ref _totalRequests);
        var successfulRequests = Interlocked.Read(ref _successfulRequests);
        var compliantRequests = Interlocked.Read(ref _compliantRequests);
        var totalElapsedMs = Interlocked.Read(ref _totalElapsedMs);

        if (totalRequests == 0)
        {
            return SlaSnapshot.Empty;
        }

        return new SlaSnapshot(
            totalRequests,
            successfulRequests,
            compliantRequests,
            Math.Round(successfulRequests * 100m / totalRequests, 2),
            Math.Round(compliantRequests * 100m / totalRequests, 2),
            Math.Round(totalElapsedMs / (decimal)totalRequests, 2));
    }
}

record SlaSnapshot(
    long TotalRequests,
    long SuccessfulRequests,
    long CompliantRequests,
    decimal MeasuredAvailabilityPercent,
    decimal MeasuredSlaCompliancePercent,
    decimal AverageResponseTimeMs)
{
    public static SlaSnapshot Empty { get; } = new(0, 0, 0, 100, 100, 0);
}

class SlaHeaderOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!context.ApiDescription.RelativePath?.StartsWith("api/", StringComparison.OrdinalIgnoreCase) ?? true)
        {
            return;
        }

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-SLA-Tier",
            In = ParameterLocation.Header,
            Required = false,
            Description = "Optional SLA tier used for measuring the request. Supported values: standard, premium, critical. Defaults to standard when omitted or unknown.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String
            }
        });

        operation.Description = string.IsNullOrWhiteSpace(operation.Description)
            ? "Responses include X-SLA-Tier, X-SLA-Target-Ms, X-SLA-Elapsed-Ms, and X-SLA-Compliant headers."
            : $"{operation.Description} Responses include X-SLA-Tier, X-SLA-Target-Ms, X-SLA-Elapsed-Ms, and X-SLA-Compliant headers.";
    }
}
