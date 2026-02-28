# microservices-dotnet-sample

## Overview
`microservices-dotnet-sample` is a .NET 8 distributed systems reference project that demonstrates event-driven microservices using RabbitMQ.

This repository focuses on production-relevant fundamentals:
- service isolation and bounded responsibilities
- asynchronous communication between services
- containerized runtime with environment-based configuration
- baseline observability through health checks and structured logs

Event-driven microservices are important because they reduce direct coupling, improve scalability under variable load, and increase resilience by removing synchronous request dependencies between services.

## Architecture Overview
The solution contains two independently deployable services and one shared contracts library:

- `OrderService`
  - ASP.NET Core Web API
  - `POST /api/orders`
  - stores orders (EF Core InMemory for sample simplicity)
  - publishes `OrderCreated` events to RabbitMQ
- `NotificationService`
  - background worker
  - subscribes to `OrderCreated` events from RabbitMQ
  - logs notification processing
- `Contracts`
  - shared event DTO definitions used by both services

RabbitMQ acts as the message broker between producer and consumer.
Docker Compose orchestrates local multi-container execution.

### Communication model
- Services communicate asynchronously through RabbitMQ exchanges/queues.
- No direct runtime dependency exists between `OrderService` and `NotificationService`.
- Compared to synchronous HTTP service-to-service calls, this pattern improves fault tolerance and enables independent scaling.

## Architecture Diagram (ASCII format)
```text
+--------+      HTTP       +--------------+     publish      +-----------+     consume      +--------------------+
| Client |  ----------->   | OrderService |  ------------->  | RabbitMQ  |  ------------->  | NotificationService|
+--------+                 +--------------+                   +-----------+                   +--------------------+
```

## Tech Stack
- .NET 8
- ASP.NET Core Web API
- Background Worker Service
- RabbitMQ
- Docker & Docker Compose
- Health Checks
- `ILogger`

## Event Flow
1. Client sends `POST /api/orders`.
2. `OrderService` validates and stores the order.
3. `OrderService` publishes an `OrderCreated` event to RabbitMQ.
4. `NotificationService` consumes the event from its queue.
5. `NotificationService` logs the notification action.

## Running Locally (Without Docker)
### Prerequisites
- .NET SDK 8.x
- RabbitMQ running locally (with management plugin optional)

### Start RabbitMQ manually
If RabbitMQ is installed as a local service:
- ensure broker is running on `localhost:5672`
- default credentials in this sample: `guest/guest`

Alternative quick start using containerized RabbitMQ only:
```bash
docker run -d --name rabbitmq-local \
  -p 5672:5672 -p 15672:15672 \
  rabbitmq:3.13-management
```

### Run services
From repository root (two terminals):

```bash
dotnet run --project src/NotificationService
```

```bash
dotnet run --project src/OrderService
```

## Running With Docker (Recommended)
From repository root:

```bash
docker compose up --build
```

### Exposed ports
- `OrderService`: `http://localhost:5001`
- `NotificationService`: `http://localhost:5002`
- RabbitMQ broker: `localhost:5672`
- RabbitMQ UI: `http://localhost:15672`

### Test with curl
```bash
curl -X POST "http://localhost:5001/api/orders" \
  -H "Content-Type: application/json" \
  -d "{\"customerName\":\"Alice\",\"amount\":129.99}"
```

You can also use Postman with the same endpoint/body.

### Health endpoints
- `http://localhost:5001/health`
- `http://localhost:5002/health`

## Health Checks
Both services expose `/health` and include:
- self/liveness check
- RabbitMQ connectivity check

This provides a minimal readiness signal for local orchestration and production probes.

## Deployment Strategy
This architecture can be deployed to:
- Azure Container Apps
- AWS ECS (Fargate)
- Kubernetes (AKS/EKS/GKE)

Containerization ensures consistent runtime behavior across environments.
Configuration is externalized via environment variables (for RabbitMQ host, credentials, exchange, routing keys, queue names), enabling environment-specific deployment without code changes.

## Production Considerations
- Retry policies: add bounded retries with backoff for publish/consume operations.
- Dead-letter queues: route poison messages for safe inspection/reprocessing.
- Monitoring and logging: centralize structured logs and collect broker/application metrics.
- Independent scaling: scale API and consumer replicas based on distinct workload patterns.
- Observability: add distributed tracing, correlation IDs, and dashboards/alerts.

## Why This Project Matters
This repository demonstrates practical backend engineering signals relevant to senior review:
- distributed systems fundamentals
- service isolation and bounded responsibilities
- event-driven architecture
- asynchronous messaging patterns
- container orchestration readiness
- reliability-oriented design thinking

## Repository Structure
```text
microservices-dotnet-sample/
|-- src/
|   |-- Contracts/
|   |   `-- Events/
|   |-- OrderService/
|   |   |-- Application/
|   |   |-- Domain/
|   |   |-- Infrastructure/
|   |   |-- Controllers/
|   |   `-- Program.cs
|   `-- NotificationService/
|       |-- Infrastructure/
|       |-- Worker.cs
|       `-- Program.cs
|-- docker-compose.yml
`-- README.md
```

## Example API Request
```bash
curl -X POST "http://localhost:5001/api/orders" \
  -H "Content-Type: application/json" \
  -d "{\"customerName\":\"Alice\",\"amount\":129.99}"
```

## Future Improvements
- Add OpenTelemetry for distributed tracing and metrics
- Add API Gateway for centralized ingress and routing
- Replace InMemory storage with PostgreSQL or SQL Server
- Add authentication/authorization (JWT/OIDC)
- Add integration tests with Testcontainers
