# DamageCause and customer reporting changes

## Architecture and schema

Controller -> Application service -> UnitOfWork / repository -> EF/PostgreSQL.
Uses existing ApiResponse/PagedResult, JWT role gates, FluentValidation and Base audit
conventions. No frontend, CQRS, MediatR, extra reporting architecture or official seeds.

DamageCauses follows the existing PascalCase table convention (conceptual damage_causes):

| Field | Database | Behavior |
| --- | --- | --- |
| Id | uuid PK | Generated |
| CauseCode | cause_code varchar(100), nullable unique index | Trimmed; blank becomes null; uniqueness case-sensitive like RepairAction |
| CauseName | cause_name varchar(255), required | Trimmed, nonblank |
| IsActive | is_active boolean | Default true |
| Audit | Base fields | CreatedDate, ModifiedDate, CreatedBy, ModifiedBy, IsDeleted; same master-data convention |

No AssetType/ComponentType relationship. No confirmed list was seeded. Multiple null
codes are allowed by PostgreSQL; duplicates when supplied are rejected.

## API

| Endpoint | ADMIN | USER |
| --- | --- | --- |
| GET /api/damage-causes | All statuses; optional filters | Active only, regardless of attempts to request inactive |
| GET /api/damage-causes/{id} | Any nondeleted cause | Active only; inactive/missing is 404 |
| POST /api/damage-causes | Create | 403 |
| PUT /api/damage-causes/{id} | Edit and activate/deactivate | 403 |
| DELETE /api/damage-causes/{id} | Deactivate only | 403 |

Anonymous requests require authentication. DELETE sets IsActive=false; no physical
deletion or history rewrite. Reactivation uses PUT with IsActive=true, matching the
existing RepairAction lifecycle. GET supports Search (code/name), IsActive, PageNumber,
PageSize (defaults 1/10, max 100), stable CauseName/Id ordering and scoped totalCount.
USER IsActive=false returns an empty list, not inactive lookup values.

POST: `{ "causeCode": "<optional code>", "causeName": "<required name>" }`.
PUT has the same fields plus `isActive` (default true, like RepairAction PUT).
Create/update/delete return HTTP 200 and a success string in ApiResponse.result.
GET returns DamageCauseResponse or PagedResult<DamageCauseResponse>; response fields:
id, causeCode, causeName, isActive, createdDate, modifiedDate. No navigation entities.
Invalid name/code/query returns 400; missing update/delete returns 404.

## RepairRecord integration and history

Nullable DamageCauseId is added to both create/update DTOs and RepairRecord.
Rules apply to both ADMIN and USER after existing record ownership and period checks:

1. DamageCauseId supplied: must exist, not be deleted and be active. Server copies
   CauseName into Cause, ignoring conflicting frontend Cause text.
2. No DamageCauseId: nonblank custom Cause is required, trimmed and stored with null FK.
3. Neither selection nor custom text: 400. Guid.Empty selection is invalid.

Selecting the same cause again on an explicit PUT refreshes Cause from its current
name; switching to custom clears DamageCauseId. A selected inactive cause is rejected
on update too. Merely renaming/deactivating master data never rewrites records.
Selection uses a SHARE row lock in the existing RepairRecord transaction, so a
concurrent master rename/deactivation cannot slip between validation and snapshot save.

RepairRecord list/detail exposes damageCauseId, damageCauseName (current master label)
and cause (historical recorded snapshot). Reporting/export deliberately displays cause,
not the current label. Financial snapshot and period/ownership logic remain unchanged.

Existing null/text Cause history remains readable; no backfill or auto-classification.
Editing a legacy blank record now requires a selection or custom cause. This is the
intentional customer-requested validation change, not a migration of old text.

## Migration and verification

20260911073351_AddDamageCauses creates DamageCauses plus nullable
RepairRecords.damage_cause_id, its index and a RESTRICT FK (no cascading record delete).
No other tables are altered and Cause is untouched. Applied to development only.
The pre/post migration history comparison passed for the one existing RepairRecord;
its financial/cause/audit values stayed unchanged and new FK remained null.
EF has-pending-model-changes reports no changes after the migration.

Build and integration runner: 0 warnings/errors. Customer suite: 1,298 checks passed.
Existing Reporting: 415 passed. CRUD regression: 103 passed; the old nullable-cause
creation test now checks rejection then supplies custom text, reflecting the new rule.
Tests cover master CRUD/auth/lookup/uniqueness, invalid and inactive selection, update
switching, custom text, legacy null reads, rename snapshots, multi-route ownership,
actual XLSX contents, precision, empty results, filters and Swagger. Test fixtures and
temporary accounts were cleaned; no arbitrary customer cause list remains.

See RepairRecordReporting.md for export contracts, columns, numeric precision and
memory/Excel limits. Official cause codes/names and any exact customer template remain
business inputs to confirm separately.

## Files created in this customer update

- Domain/Entity/DamageCause.cs
- Infrastructure/Configuration/DamageCauseConfig.cs
- Infrastructure/Repositories/DamageCauseRepository.cs
- Application/Repository/IDamageCauseRepository.cs
- Application/Interface/IDamageCauseService.cs
- Application/Services/DamageCauseService.cs
- API/Controller/DamageCauseController.cs
- API/DamageCauseOperationFilter.cs
- Application/Request/DamageCause/{CreateDamageCauseRequest,UpdateDamageCauseRequest,DamageCauseQueryRequest}.cs
- Application/Response/DamageCause/DamageCauseResponse.cs
- Application/Validator/DamageCause/DamageCauseRequestValidators.cs
- Application/Common/ReportExportException.cs
- Application/Interface/IRepairReportWorkbookWriter.cs
- Application/Response/RepairReport/RepairReportExportData.cs
- Infrastructure/Services/RepairReportWorkbookWriter.cs
- Infrastructure/Migrations/20260911073351_AddDamageCauses.cs and .Designer.cs
- tests/RepairRecord.IntegrationTests/CustomerReportingTests.cs
- docs/DamageCause.md

## Files modified in this customer update

- API/Program.cs (DI), API/Controller/RepairReportController.cs, API/RepairReportOperationFilter.cs
- Application/IUnitOfWork.cs, Infrastructure/UnitOfWork.cs, Infrastructure/AppDbContext.cs
- Domain/Entity/RepairRecord.cs, Infrastructure/Configuration/RepairRecordConfig.cs
- Application/Request/RepairRecord/{CreateRepairRecordRequest,UpdateRepairRecordRequest}.cs
- Application/Validator/RepairRecord/{CreateRepairRecordRequestValidator,UpdateRepairRecordRequestValidator}.cs
- Application/Response/RepairRecord/RepairRecordResponse.cs, Application/MyMapper/MapperConfigurationsProfile.cs
- Application/Services/RepairRecordService.cs, Infrastructure/Repositories/RepairRecordRepository.cs
- Application/Response/RepairReport/RepairReportSummaryResponse.cs
- Application/Repository/IRepairRecordRepository.cs, Infrastructure/Repositories/RepairRecordRepository.Reports.cs
- Application/Interface/IRepairReportService.cs, Application/Services/RepairReportService.cs
- Infrastructure/Migrations/AppDbContextModelSnapshot.cs
- tests/RepairRecord.IntegrationTests/Program.cs
- docs/RepairRecord.md, docs/RepairRecordReporting.md

Pre-existing working-tree changes were preserved. No frontend/configuration-secret
changes, package upgrades or master-data seed modifications were made for this task.
