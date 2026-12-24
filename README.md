# IWSMS Backend

Reusable .NET 8 backend foundation for the Inland Waterway Signal Management System.

The current scope contains authentication, JWT authorization, account and role management,
Route/AssetType/ComponentType/Asset/AssetComponent management, PostgreSQL/Entity Framework
Core infrastructure, validation, exception handling, Swagger, CORS, health checks, and local
file storage.

## Projects

- `API`: HTTP endpoints, middleware, dependency injection, Swagger, and application startup.
- `Application`: application use cases, DTOs, validation, mapping, and abstractions.
- `Domain`: business entities, shared audit fields, and application configuration models.
- `Infrastructure`: EF Core persistence, repositories, seeding, migrations, and file storage.

## Local configuration

Copy `.env.example` to `.env`, replace every `CHANGE_ME` value, then run:

```bash
docker compose up --build
```

The API is exposed at `http://localhost:8081`; its health endpoint is `/health`.

## Development Excel master-data seed

The explicit seed command imports the worksheet `THBH chi tiet_2025_Trạm 1` from the
customer workbook in `Infrastructure/SeedData`. It seeds only Routes, AssetTypes,
ComponentTypes, Assets, and AssetComponents. Normal API startup never runs this import.

From the repository root, inspect the workbook without database writes:

```bash
dotnet run --project API -- --seed-excel --dry-run
```

Import into a Development database:

```bash
dotnet run --project API -- --seed-excel
```

If Assets or AssetComponents already exist, the non-reset command stops because the
workbook has no safe unique Asset key. To explicitly replace only the five master-data
tables in a Development database:

```bash
dotnet run --project API -- --seed-excel --reset
```

An alternate `.xlsx` path can follow `--seed-excel`. Database writes, including reset,
are blocked outside the Development environment. The importer uses ClosedXML 0.104.2 to
resolve merged multi-row headers and read typed Excel cells.
