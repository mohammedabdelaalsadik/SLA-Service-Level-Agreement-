# SLA API Demo with ASP.NET Core

This project is a small ASP.NET Core Web API that demonstrates how an API can expose and measure SLA behavior.

It includes:

- API endpoints that represent normal business features.
- SLA plans with different response-time and availability commitments.
- Middleware that measures every request and adds SLA headers.
- In-memory SLA metrics for demo and teaching purposes.
- Documentation explaining what an SLA is and how to use the sample API.

## Run the API

```powershell
dotnet run --project .\SlaApiDemo.csproj
```

The default HTTP URL is:

```text
http://localhost:5256
```

Open Swagger API docs:

```text
http://localhost:5256/swagger
```

## Try It

List SLA plans:

```http
GET http://localhost:5256/api/sla/plans
```

Call a normal API with the premium SLA tier:

```http
GET http://localhost:5256/api/orders/ORD-1001?delayMs=120
X-SLA-Tier: premium
```

Force a slow response so the request violates the SLA:

```http
GET http://localhost:5256/api/orders/ORD-1002?delayMs=900
X-SLA-Tier: critical
```

Every response includes headers like:

```text
X-SLA-Tier: premium
X-SLA-Target-Ms: 250
X-SLA-Elapsed-Ms: 121
X-SLA-Compliant: true
```

## Project Files

- `Program.cs`: Minimal API endpoints, SLA middleware, SLA catalog, and metrics classes.
- `SlaApiDemo.http`: Ready-to-run sample requests for Visual Studio, VS Code REST Client, or Rider.
- `docs/SLA.md`: Explains what SLA means.
- `docs/API-USAGE.md`: Explains how to use this API and interpret SLA responses.

## Demo Limitation

The metrics are stored in memory. They reset when the application restarts. A production system would usually write request telemetry, uptime checks, incidents, and customer entitlement data to durable storage and monitoring tools.
