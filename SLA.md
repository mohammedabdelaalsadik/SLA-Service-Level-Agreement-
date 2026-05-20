# What Is an SLA?

SLA means Service Level Agreement.

An SLA is an agreement between a service provider and a customer that defines the expected level of service. For APIs, an SLA usually explains how available, fast, supportable, and reliable the API should be.

## Common SLA Terms

Availability is the percentage of time the service should be usable. For example, 99.9% monthly availability means the API should be reachable for almost the entire month.

Response time is how quickly the API should respond. For example, a premium API plan may promise that normal requests complete within 250 ms.

Error rate is the percentage of failed requests. Many API SLAs define which HTTP status codes count as provider failures. A common rule is that `5xx` responses count against the provider, while many `4xx` responses are caused by client input and do not count.

Support response time is how quickly the provider should respond to support tickets or incidents.

Service credit is compensation given to the customer when the provider misses the SLA. This is usually a percentage discount or invoice credit.

Exclusions are events that do not count against the SLA. Examples include customer misuse, scheduled maintenance, internet provider outages outside the provider's control, or force majeure events.

## Example SLA

| Tier | Availability | Response time | Support response | Monthly credit |
| --- | ---: | ---: | --- | ---: |
| Standard | 99.5% | 500 ms | Next business day | 5% |
| Premium | 99.9% | 250 ms | 4 business hours | 10% |
| Critical | 99.95% | 150 ms | 1 hour | 25% |

## SLA vs SLO vs SLI

SLI means Service Level Indicator. It is the actual measurement, such as request latency, uptime, or error rate.

SLO means Service Level Objective. It is the internal target, such as 99.9% availability or p95 latency under 250 ms.

SLA means Service Level Agreement. It is the external promise to the customer, often with business consequences if missed.

## 9 Key SLA Concepts

| Key | Brief |
| --- | --- |
| Availability | Measures how often the API is reachable and working. |
| Latency | Measures how quickly the API responds to requests. |
| Throughput | Measures how many requests the API can handle in a time period. |
| Error rate | Measures how many requests fail because of server or dependency problems. |
| Timeout | Limits how long a request or dependency call can run. |
| Retry policy | Repeats temporary failed operations using controlled retry rules. |
| Circuit breaker | Stops calling an unhealthy dependency for a short time to protect the system. |
| Monitoring | Collects metrics needed to prove SLA compliance and trigger alerts. |
| Logging | Records request and error details needed for SLA investigation. |

## Core SLA Concepts in .NET APIs

### 1. Availability

Availability defines how long the API is operational. For example, `99.9%` uptime means the API can be unavailable for only about 43 minutes per month.

In .NET systems, availability usually depends on load balancing, health checks, Kubernetes, auto scaling, and redundancy.

ASP.NET Core example:

```csharp
builder.Services.AddHealthChecks();
app.MapHealthChecks("/health");
```

### 2. Response Time and Latency

Response time defines the maximum acceptable API latency. A common target is `95% of requests under 300 ms`.

Important latency metrics include average response time, p95, p99, and maximum latency. In .NET APIs, latency is often affected by EF Core queries, Redis cache usage, external APIs, serialization, and database indexes.

Useful tools include Application Insights, OpenTelemetry, Prometheus, and Grafana.

### 3. Throughput

Throughput defines how many requests the API can handle, such as `5000 requests per minute`.

In .NET, throughput can be improved with `async`/`await`, connection pooling, caching, background queues, and rate limiting.

```csharp
builder.Services.AddRateLimiter(...);
```

### 4. Error Rate

Error rate defines the acceptable failure percentage, such as `error rate < 1%`.

Track server errors, timeout errors, dependency failures, and validation failures. Use global exception middleware, structured logging, and correlation IDs.

```csharp
app.UseExceptionHandler();
```

### 5. Timeout Management

Timeouts prevent long-running requests from consuming resources indefinitely. A typical API SLA might require requests to timeout after 30 seconds.

```csharp
httpClient.Timeout = TimeSpan.FromSeconds(30);
```

Also use `CancellationToken` and timeout policies, such as Polly timeout policies.

### 6. Retry Policies

Retry policies help distributed systems handle temporary failures. Use exponential backoff, circuit breakers, and transient fault handling.

Popular .NET library: Polly.

```csharp
services.AddHttpClient()
    .AddTransientHttpErrorPolicy(policy =>
        policy.WaitAndRetryAsync(3, retry =>
            TimeSpan.FromSeconds(Math.Pow(2, retry))));
```

### 7. Circuit Breaker

A circuit breaker protects an API from cascading failures. If an external service is failing, the API can temporarily stop calling it.

```csharp
.AddCircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
```

### 8. Monitoring and Observability

Monitoring is one of the most important SLA concepts. Without monitoring, there is no reliable SLA validation, alerting, or reliability reporting.

Track latency, CPU, memory, database calls, error rate, and queue length.

Strong .NET observability stacks commonly use OpenTelemetry, Grafana, Prometheus, Seq, ELK, or Application Insights.

### 9. Logging

SLA investigations depend on logs. Use structured logging, correlation IDs, and request tracing.

```csharp
Log.Information(
    "Request {TraceId} took {ElapsedMs} ms",
    traceId,
    elapsed);
```

Common tools include Serilog and Seq.

### 10. API Versioning

SLA commitments often include backward compatibility. API versioning helps support existing clients while newer APIs evolve.

```csharp
services.AddApiVersioning();
```

Example routes:

```text
/api/v1/products
/api/v2/products
```

### 11. Security SLA

Security is part of an SLA. It can include JWT authentication, rate limiting, DDoS protection, HTTPS, and secret management.

Common tools and protocols include OAuth2, OpenIddict, IdentityServer, and Azure Key Vault.

### 12. Scalability

APIs must scale under load. In .NET systems, scalability often uses Kubernetes HPA, Docker, stateless APIs, and Redis distributed cache.

This is especially important for SaaS, logistics, and AI systems.

### 13. Caching

Caching is critical for SLA performance. Common options include Redis, output caching, and memory cache.

```csharp
builder.Services.AddStackExchangeRedisCache(...);
```

### 14. Queue and Background Processing

Long work should not block API requests. Use a queue and process work in the background.

Common tools include Hangfire, RabbitMQ, Kafka, and MassTransit.

```text
API -> Queue -> Background Worker
```

This pattern is important for emails, AI processing, reports, and notifications.

### 15. Database Performance

Database performance has a large SLA impact. Optimize indexes, query plans, pagination, and read replicas.

In EF Core, avoid N+1 queries, use projections, and use `AsNoTracking()` for read-only queries.

```csharp
.AsNoTracking()
.Select(x => ...)
```

### Enterprise SLA Architecture Example

```text
Client
  -> API Gateway
  -> .NET API
  -> Redis Cache
  -> SQL/PostgreSQL
  -> RabbitMQ
  -> Workers
```

Monitoring can use OpenTelemetry, Grafana, and Prometheus. Reliability patterns can use Polly, health checks, and Kubernetes.

### Most Important SLA Metrics

| Metric | Target |
| --- | --- |
| Availability | 99.9% |
| P95 latency | < 300 ms |
| Error rate | < 1% |
| CPU usage | < 70% |
| Memory usage | Stable |
| DB query time | < 100 ms |
| Queue delay | Minimal |

## How This Project Demonstrates SLA Concepts

This demo has three SLA plans: `standard`, `premium`, and `critical`.

The API reads the requested tier from the `X-SLA-Tier` request header. If no tier is sent, it uses `standard`.

For every request, middleware measures elapsed time and adds these response headers:

| Header | Meaning |
| --- | --- |
| `X-SLA-Tier` | The SLA tier applied to the request. |
| `X-SLA-Target-Ms` | The response-time target for the tier. |
| `X-SLA-Elapsed-Ms` | The measured request duration. |
| `X-SLA-Compliant` | Whether the request met the target and avoided a server error. |

The `/api/sla/status` endpoint summarizes measured availability and compliance since the app started.

## Production Notes

In a real production API, SLA enforcement usually needs:

- Authentication and customer entitlement checks.
- Durable telemetry storage.
- External uptime monitoring.
- Clear incident management.
- Separate metrics for availability, latency percentiles, error budget, maintenance, and support response.
- Legal review of the SLA document.

This sample keeps everything in one project so the core idea is easy to see.
