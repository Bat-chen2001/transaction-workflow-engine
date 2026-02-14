# Transaction Workflow Engine

Backend service built with .NET 10 that manages customer transactions through a configurable, data-driven workflow.

The workflow (statuses and allowed transitions) is stored in the database and can be managed dynamically via API — no hardcoded enums.

---

# How to Run

## Prerequisites

- .NET 10 SDK  
- SQL Server LocalDB (or SQL Server Express)

## Steps

1. Restore packages:

```bash
dotnet restore
```

2. Update connection string if needed  
File: `TransactionWorkflowEngine.Api/appsettings.json`

Default:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=TransactionWorkflowDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

3. Run the API:

```bash
cd TransactionWorkflowEngine.Api
dotnet run
```

4. Swagger will be available at:

```
https://localhost:<port>/swagger
```

5. Run tests:

```bash
dotnet test
```

---

# Design Decisions

## 1. Data-Driven Workflow (No Enums)

Statuses and transitions are stored in the database.  
This allows modifying the workflow without code changes.

A unique constraint on `(FromStatusId, ToStatusId)` ensures duplicate transitions cannot be created.

---

## 2. Separation of Concerns

The solution is split into:

- **Domain** – Entities, service interfaces, business rules
- **Infrastructure** – EF Core, DbContext, service implementations
- **API** – Controllers (HTTP layer only)

Controllers do not access the database directly.  
All status transition logic is centralized inside services (`WorkflowService`, `TransactionService`).

This keeps controllers thin and makes business logic easier to test.

---

## 3. Transition Validation in a Single Place

All transition validation logic exists inside the workflow service.

The controller only:
- Receives the request
- Delegates to the service
- Maps exceptions to HTTP responses

This ensures status change rules are not duplicated across the application.

---

## 4. Optimistic Concurrency

The `Transactions` table includes a `RowVersion` column.

EF Core optimistic concurrency is used to prevent race conditions when two updates happen at the same time.

If a conflict occurs, the API returns **409 Conflict**.

---

## 5. Workflow Caching

Allowed transitions are cached in memory with a 30-minute TTL.

- Cache key: `FromStatusId`
- Cache invalidated when new transitions are added via admin API

This reduces database lookups for frequently checked transitions.

---

## 6. Status History

Every successful transition creates a record in `TransactionHistories`.

This includes:
- From status
- To status
- Timestamp
- Reason

This provides a complete audit trail.

---

## 7. Tests

- Unit tests cover workflow validation logic.
- Integration tests verify transition endpoint behavior.

Business logic is tested independently from the HTTP layer.

---

# Tradeoffs

## 1. In-Memory Cache Only

The workflow cache is in-memory.  
In a multi-instance deployment, a distributed cache (e.g., Redis) would be required.

---

## 2. No Authentication / Authorization

The assignment did not require security.  
In production, admin endpoints would require proper authentication and role-based access control.

---

## 3. No Pagination

History endpoint returns full history.  
For large datasets, pagination would be necessary.

---

## 4. Basic Error Handling Strategy

Exceptions are mapped to HTTP status codes in a simple way.  
In a larger system, a centralized middleware-based error handling strategy would be preferable.

---

## 5. Single Workflow Version

The current implementation supports a single active workflow.  
Workflow versioning could be added if historical workflow definitions need to be preserved.

---

This project was implemented with clarity and separation of concerns in mind, while keeping the solution simple and focused on the assignment requirements.

