# API Usage Guide

This API demonstrates two ideas:

- How clients call normal .NET API endpoints.
- How providers can expose SLA-related metadata and measurements.

## Base URL

```text
http://localhost:5256
```

## Swagger Documentation

Interactive Swagger documentation is available at:

```text
http://localhost:5256/swagger
```

The Swagger page documents every API endpoint, request parameter, request body, response type, and the optional `X-SLA-Tier` request header used by the SLA middleware.

## Select an SLA Tier

Send the `X-SLA-Tier` header with one of these values:

- `standard`
- `premium`
- `critical`

Example:

```http
GET /api/orders/ORD-1001 HTTP/1.1
Host: localhost:5256
X-SLA-Tier: premium
Accept: application/json
```

If the header is missing or invalid, the API uses `standard`.

## Endpoints

### `GET /api/sla/plans`

Returns the SLA plans supported by the API.

### `GET /api/catalog`

Returns sample products.

Optional query parameter:

| Parameter | Description |
| --- | --- |
| `delayMs` | Simulates API latency. Max value is 5000. |

### `GET /api/orders/{orderId}`

Returns a sample order.

Optional query parameter:

| Parameter | Description |
| --- | --- |
| `delayMs` | Simulates API latency. Max value is 5000. |

### `GET /api/sla/status`

Returns measured SLA status since the app started.

The response includes:

- Total requests.
- Successful requests.
- Compliant requests.
- Measured availability percentage.
- Measured SLA compliance percentage.
- Average response time.

### `POST /api/incidents`

Records a demo incident.

Request body:

```json
{
  "service": "orders-api",
  "severity": "major",
  "description": "Elevated latency for critical tier customers"
}
```

### `GET /api/incidents`

Lists recorded demo incidents.

## Response Headers

Every API response includes SLA headers:

```text
X-SLA-Tier: premium
X-SLA-Target-Ms: 250
X-SLA-Elapsed-Ms: 121
X-SLA-Compliant: true
```

Use these headers to explain how a client can observe whether a single request met the expected SLA target.

## Example with curl

```powershell
curl.exe -i "http://localhost:5256/api/orders/ORD-1001?delayMs=120" -H "X-SLA-Tier: premium"
```

Slow critical-tier request:

```powershell
curl.exe -i "http://localhost:5256/api/orders/ORD-1002?delayMs=900" -H "X-SLA-Tier: critical"
```

Expected result:

```text
X-SLA-Tier: critical
X-SLA-Target-Ms: 150
X-SLA-Compliant: false
```

## How the .NET Code Works

The application uses ASP.NET Core minimal APIs in `Program.cs`.

`SlaCatalog` stores the available SLA plans.

`SlaMetrics` records request counts, successful requests, compliant requests, average response time, and demo incidents.

The middleware uses `Stopwatch` to time each request. Before the response is sent, it writes SLA headers and records the result.
