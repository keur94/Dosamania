---
name: service-repo-refactor
description: Refactors ASP.NET Core controllers into a strict Controller -> Service -> Repository architecture.
---

# Service-Repository Refactoring Rules

When refactoring any .NET feature or endpoint, enforce these boundaries:

1. **Controllers (`Controllers/`)**
   - Only handle HTTP routing, model validation, and returning `ActionResult` / `TypedResults`.
   - Never inject `DbContext` or `IRepository` directly into a Controller; inject only `IService` interfaces.
   - Map entities to Request/Response DTOs (`record` types) so database entities are never exposed over the API.

2. **Services (`Services/` & `Services/Interfaces/`)**
   - Contain all business logic, calculations, and orchestration.
   - Depend on `IRepository` interfaces via constructor Dependency Injection.
   - Return domain models or Result objects, never HTTP status codes (`NotFound()`, `BadRequest()`).

3. **Repositories (`Repositories/` & `Repositories/Interfaces/`)**
   - Encapsulate all EF Core / Dapper / SQL queries.
   - Keep business logic out of repositories; expose clean async data methods (`GetByIdAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`) accepting `CancellationToken`.

4. **Code Quality & DI**
   - Register all new interfaces in `Program.cs` (or a dedicated `DependencyInjection.cs` extension) using `AddScoped`.
   - Replace hardcoded magic values/strings with `IOptions<T>` or `appsettings.json` configuration.
   - Add XML doc comments (`/// <summary>`, `<param>`, `<returns>`) on all service and repository interfaces.
