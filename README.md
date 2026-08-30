# IWSMS Backend

Reusable .NET 8 backend foundation for the Inland Waterway Signal Management System.

The current scope contains authentication, JWT authorization, account and role management,
PostgreSQL/Entity Framework Core infrastructure, validation, exception handling, Swagger,
CORS, health checks, and local file storage. IWSMS business entities are intentionally not
included yet.

## Projects

- `API`: HTTP endpoints, middleware, dependency injection, Swagger, and application startup.
- `Application`: account/auth/role use cases, DTOs, validation, mapping, and abstractions.
- `Domain`: account, role, shared audit fields, and application configuration models.
- `Infrastructure`: EF Core persistence, repositories, seeding, migrations, and file storage.

## Local configuration

Copy `.env.example` to `.env`, replace every `CHANGE_ME` value, then run:

```bash
docker compose up --build
```

The API is exposed at `http://localhost:8081`; its health endpoint is `/health`.
