# RepairRecord implementation and integration report

## Scope / architecture

One row records one actual repair action on one Asset in one MaintenancePeriod.
This is transactional history, not master data.

Uses the existing Controller -> Service -> UnitOfWork / Repository -> EF Core /
PostgreSQL architecture. Uses existing Base audit conventions, AutoMapper,
FluentValidation, ApiResponse, PagedResult, current-account claims, JWT authorization,
exception middleware, and UnitOfWork transactions. No CQRS/MediatR, direct controller
DbContext access, frontend, or new workflow status. Reporting/export are documented in RepairRecordReporting.md.
Existing master-data services/controllers and seeder were not changed.

## Entity / database

Table: RepairRecords, following the existing PascalCase table naming convention.

| Entity field | Column / type | Required |
| --- | --- | --- |
| Id | Id / uuid | Yes, generated |
| PeriodId | period_id / uuid | Yes |
| AssetId | asset_id / uuid | Yes |
| RepairActionId | repair_action_id / uuid | Yes |
| ComponentTypeId | component_type_id / uuid | No |
| PriceItemId | price_item_id / uuid | Nullable schema, always populated by normal create/update |
| DocumentId | document_id / uuid | No |
| Cause | cause / text | No |
| DamageCauseId | damage_cause_id / uuid | Nullable, FK to DamageCauses |
| Quantity | quantity / numeric(18,3) | Yes, > 0 |
| Unit | unit / varchar(50) | Yes, server snapshot |
| UnitPriceSnapshot | unit_price_snapshot / numeric(18,2) | Yes, >= 0 |
| AmountSnapshot | amount_snapshot / numeric(18,2) | Yes, >= 0 |
| Note | note / text | No |
| CreatedBy | created_by / uuid | Yes |
| ModifiedBy | modified_by / uuid | No |
| CreatedDate | created_at / timestamptz | Yes |
| ModifiedDate | modified_at / timestamptz | No |
| IsDeleted | is_deleted / boolean | Inherited Base, default false |

Conceptual UpdatedBy/UpdatedAt are implemented as ModifiedBy/ModifiedDate to match
the existing Base, rather than duplicating audit properties.

Nine FK relationships, all ON DELETE RESTRICT:

- PeriodId -> MaintenancePeriods.Id
- AssetId -> Assets.Id
- RepairActionId -> RepairActions.Id
- ComponentTypeId -> ComponentTypes.Id
- PriceItemId -> PriceItems.Id
- DocumentId -> Documents.Id
- DamageCauseId -> DamageCauses.Id
- CreatedBy -> Users.Id (CreatedByAccount navigation)
- ModifiedBy -> Users.Id (ModifiedByAccount navigation)

All FK columns have EF-convention nonunique indexes. Check constraints enforce
positive quantity and nonnegative monetary values. No business uniqueness constraint:
multiple records for the same period/asset/action are allowed.
No redundant RouteId, Year or Quarter is persisted.

## HTTP contract / permissions

All endpoints require an authenticated ADMIN or USER.

| Endpoint | ADMIN | USER |
| --- | --- | --- |
| GET /api/repair-records | All matching records | Own matching records |
| GET /api/repair-records/{id} | Any record | Own only |
| POST /api/repair-records | OPEN period | OPEN period |
| PUT /api/repair-records/{id} | Source and target periods OPEN | Own, source and target periods OPEN |
| DELETE /api/repair-records/{id} | OPEN period | Own, OPEN period |

USER ownership is enforced through the authenticated account ID, not request fields.
Lists constrain both rows and counts in SQL. USER CreatedBy query filters are ignored
in favor of their actual account ID. ADMIN may use CreatedBy as a filter.
Detail/update/delete of another user's record returns the same 404 as missing records,
without exposing its content/existence.

ADMIN is detected using the authenticated ClaimsPrincipal.IsInRole mapping.
IClaimService provides the current account ID. This avoids relying on the existing
ClaimDTO.Role lookup of a literal Role claim, which is not the principal role mapping.
No authentication module was changed.

Create/update Content-Type is application/json:

```json
{
  "periodId": "<uuid>",
  "assetId": "<uuid>",
  "repairActionId": "<uuid>",
  "componentTypeId": null,
  "documentId": null,
  "damageCauseId": null,
  "cause": "Peeling reflective film",
  "quantity": 2.08,
  "note": null
}
```

PeriodId, AssetId, RepairActionId must be nonempty UUIDs.
Optional IDs may be null, but not Guid.Empty.
Quantity is required in effect (omission defaults to zero and fails validation).
Note is trimmed; blank becomes null. New create/update requests must supply an active
DamageCauseId OR nonblank custom Cause. When selected, the server copies CauseName
into Cause, overriding conflicting client text. With no selection, custom text is
trimmed and DamageCauseId is null. Both missing/blank returns 400. Existing historical
null/text Cause values remain readable and are not backfilled. See DamageCause.md.
PUT replaces all editable inputs and may move a record to another OPEN period.

Requests do not expose PriceItemId, Unit, UnitPriceSnapshot, AmountSnapshot, creator,
or audit fields. Unknown JSON properties follow the existing ignored-field behavior.
Frontend-supplied price/audit fields cannot influence persisted values.

Success uses the existing ApiResponse and HTTP 200:

- Create: result = { id }
- Update: result = "Update repair record successfully"
- Delete: result = "Delete repair record successfully"
- Detail: result = RepairRecordResponse
- List: result = PagedResult<RepairRecordResponse>

Response fields:

Id; PeriodId; Year; Quarter; PeriodStatus; AssetId; AssetSourceCode; AssetName;
RouteId; RouteCode; RouteName; ComponentTypeId; ComponentName; ComponentSpecification;
RepairActionId; RepairActionName; PriceItemId; DocumentId; DocumentNumber; DocumentName;
DamageCauseId; DamageCauseName (current master name); Cause (historical snapshot);
Quantity; Unit; UnitPriceSnapshot; AmountSnapshot; Note;
CreatedBy; CreatedByName; CreatedDate; ModifiedBy; ModifiedByName; ModifiedDate.

JSON uses camelCase. Audit date serialization follows existing Vietnam-time
yyyy-MM-dd HH:mm:ss behavior. No full navigation/account objects or password data.
List/detail include display relationships in the repository, not per-row extra calls.
Financial display is mapped from record snapshot fields, never the current PriceItem.

## Business validation / snapshots

Every create and update validates:

1. Existing, nondeleted OPEN MaintenancePeriod.
2. Existing, nondeleted, active Asset.
3. Existing, nondeleted, active RepairAction.
4. RepairAction.AssetTypeId, when nonnull, must equal Asset.AssetTypeId.
   Null means generic, consistent with the current RepairAction repository filter.
5. Optional ComponentType must exist, be active and nondeleted, AND have a nondeleted
   AssetComponent entry for the chosen AssetId + ComponentTypeId.
   ComponentTypeId is not AssetComponent.Id.
6. Optional Document must exist and not be deleted.
7. A nondeleted PriceItem matching RepairActionId + MaintenancePeriod.Year must exist.
8. Quantity > 0, maximum 999999999999999.999, at most three decimal places.
9. Resolved price/unit must be valid; computed amount must fit numeric(18,2).

Missing price returns HTTP 400 with:
No price item exists for the repair action in year {year}
No record is saved. A matching PriceItem with UnitPrice=0 is valid.

Snapshot calculation uses decimal:

- PriceItemId = resolved PriceItem.Id
- Unit = resolved PriceItem.Unit
- UnitPriceSnapshot = resolved PriceItem.UnitPrice
- AmountSnapshot = Round(Quantity * UnitPriceSnapshot, 2, AwayFromZero)

Overflow and values exceeding numeric(18,2) are rejected before saving.
Quantity excess scale is rejected, not silently rounded before multiplication.
Example: 2.08 * 120000 = 249600.
Midpoint example: 0.5 * 0.01 = 0.005 -> persisted 0.01.
No tax or other accounting calculations were introduced.

Changing PriceItem later never updates historical records. Explicitly editing an OPEN
RepairRecord re-resolves/reprices every time, even a note-only edit. Both source and
target periods must be OPEN. CreatedBy/CreatedDate remain unchanged; ModifiedBy is the
current account and ModifiedDate is server time.

## Transactions / concurrent period locks

All writes use the existing ExecuteInTransactionAsync.
RepairRecordRepository uses parameterized PostgreSQL row locks within that transaction:

- Update/delete acquire FOR UPDATE on the owned record.
- Period validation acquires FOR SHARE on period rows and holds it through commit.
- Moves acquire source/target period locks in stable ID order.

This prevents a period status/year update from slipping between OPEN validation and
record persistence, without altering the MaintenancePeriod service.
Same-record edits/deletes are serialized. This is not a frontend ETag/version contract;
sequential valid updates are last-write-wins.

## Query / pagination

Exact query properties:
PeriodId, Year, Quarter, RouteId, AssetId, RepairActionId, ComponentTypeId,
DocumentId, CreatedBy, Search, PageNumber, PageSize.

Year 1..9999; Quarter 1..4; optional IDs cannot be Guid.Empty.
Existing paging: default PageNumber=1, PageSize=10; page >=1; size 1..100.
Search max 200 when nonblank, trimmed/case-insensitive substring over:
Asset.SourceCode, Asset.AssetName, RepairAction.ActionName, Cause,
Document.DocumentNumber.

Route filters through Asset.RouteId; year/quarter through MaintenancePeriod.
Sort is fixed CreatedDate DESC then Id ASC. No reporting/aggregation or custom sort.
PagedResult includes items, totalCount, pageNumber, pageSize, totalPages,
hasPreviousPage, hasNextPage.

## Delete / errors

Physical delete, only the RepairRecord itself, only while its period is OPEN and the
caller is ADMIN or its owning USER. No master data is deleted/deactivated.
Inherited IsDeleted is used for existing nondeleted query conventions, not a new
soft-delete API.

ApiResponse shape: statusCode, isSuccess, errorMessage, result.
Controller enum statusCode is serialized as a string; middleware can emit numeric
statusCode, as in other modules.

- 404: Repair record not found (also cross-owner access).
- 400: related entity missing/inactive, component mismatch, type mismatch,
  missing price, invalid quantity, monetary overflow, or non-OPEN period.
- 401/403: existing authentication/role/account-security middleware.
- Recognized FK violations use existing 400 middleware handling.
- Unexpected database/server errors use existing 500 middleware behavior.

## Migration / verification

Migration: 20260908071004_AddRepairRecords.
Applied to the configured development database. Only RepairRecords is created.
Nullability, all eight restrictive FKs, numeric precision, check constraints,
timestamps and nonunique FK indexes inspected.
EF has-pending-model-changes: no pending changes.

- Full solution build: success, 0 warnings, 0 errors.
- Integration runner build: success, 0 warnings, 0 errors.
- API startup and AutoMapper assertion/DI: success.
- Swagger: RepairRecord paths and request fields verified.
- RepairRecord integration runner: 103 checks passed after the customer cause rule update.
  The previous blank-cause creation fixture now asserts 400, then uses custom text;
  unrelated CRUD, pricing, ownership and lock assertions are retained.
- Existing Document HTTP regression script: 60 checks passed.
- dotnet test --no-build --no-restore: successful exit; the new integration runner
  is a standalone executable and must be run explicitly, not a test-adapter project.
- git diff --check: no whitespace errors (Git emitted existing LF/CRLF notices).

Verified scenarios include realistic decimal calculation; tampered financial/audit
input; price/unit snapshot preservation after changing PriceItem; repricing on edit;
missing price on create/update; genuine zero price; optional fields/generic action;
quantity scale/range/amount overflow; missing/empty IDs; inactive Asset/Action/Component;
component membership on create/update; incompatible AssetType; duplicates; filters/
paging; USER A vs USER B list/detail/update/delete; ADMIN operations; LOCKED source
and target periods for both roles; moving OPEN records; Document/PriceItem restrictive
deletes; concurrent period update blocking creation; midpoint rounding; physical delete.

Fixtures used a dedicated unused year and unique IDs, not changes to existing
SG008-CT071/master prices. All test records, fixture masters and test users were removed.
The existing Document test also removed its own records/files/user.

Rerun against a development API/database only, with environment variables:

- REPAIR_TEST_CONNECTION: development PostgreSQL connection string matching the API
- REPAIR_TEST_ADMIN_EMAIL
- REPAIR_TEST_ADMIN_PASSWORD
- REPAIR_TEST_URL: optional, defaults to http://localhost:5141

```powershell
dotnet run --project tests/RepairRecord.IntegrationTests
```

Do not run against production. The test creates dedicated fixtures and cleans exact IDs.
It deliberately tests price/status updates on those fixtures.

## Explicit decisions / business and design gaps

- ADMIN cannot bypass a LOCKED period through RepairRecord APIs.
- Cause: nullable storage retained for history; new create/update requires an active
  DamageCause selection or nonblank custom text following customer feedback.
- PriceItemId: nullable as in the supplied conceptual design; normal writes always
  resolve and populate it. No unpriced normal-record creation.
- DocumentId: optional as requested.
- Null RepairAction.AssetTypeId means generic, supported by existing repository logic.
- Physical delete chosen for OPEN records, as permitted in the requested MVP and
  current repository conventions. No new archival lifecycle.
- No prior monetary rounding rule found; explicit two-place AwayFromZero aligns with
  PostgreSQL numeric midpoint rounding, without introducing tax/accounting rules.
- Existing master APIs can still edit period year/quarter, reopen periods, change
  asset/component associations or change descriptive names. Those behaviors were not
  changed. Nonfinancial display fields are live related data, not historical snapshots.
  If these must become immutable once referenced, that requires a separate approved
  master-data lifecycle change.
- Component membership is checked at write time; the supplied schema stores only
  ComponentTypeId, not an AssetComponent FK. It does not prevent later removal of
  AssetComponent membership by the existing master endpoint.
- Period locking is specifically protected against concurrent mutation. Other master
  active/applicability/membership checks are point-in-time reads; no cross-module
  lifecycle locking policy was introduced.
- No bulk/concurrency stress suite or frontend was implemented. Reporting and XLSX
  export are now available; see RepairRecordReporting.md and DamageCause.md.

## Files created

- Domain/Entity/RepairRecord.cs
- Application/Interface/IRepairRecordService.cs
- Application/Repository/IRepairRecordRepository.cs
- Application/Services/RepairRecordService.cs
- Application/Request/RepairRecord/CreateRepairRecordRequest.cs
- Application/Request/RepairRecord/UpdateRepairRecordRequest.cs
- Application/Request/RepairRecord/RepairRecordQueryRequest.cs
- Application/Response/RepairRecord/RepairRecordResponse.cs
- Application/Validator/RepairRecord/CreateRepairRecordRequestValidator.cs
- Application/Validator/RepairRecord/UpdateRepairRecordRequestValidator.cs
- Application/Validator/Query/RepairRecordQueryRequestValidator.cs
- Infrastructure/Repositories/RepairRecordRepository.cs
- Infrastructure/Configuration/RepairRecordConfig.cs
- Infrastructure/Migrations/20260908071004_AddRepairRecords.cs
- Infrastructure/Migrations/20260908071004_AddRepairRecords.Designer.cs
- API/Controller/RepairRecordController.cs
- tests/RepairRecord.IntegrationTests/RepairRecord.IntegrationTests.csproj
- tests/RepairRecord.IntegrationTests/Program.cs
- docs/RepairRecord.md

## Existing files modified (integration only)

- Application/IUnitOfWork.cs
- Application/MyMapper/MapperConfigurationsProfile.cs
- Infrastructure/UnitOfWork.cs
- Infrastructure/AppDbContext.cs
- Infrastructure/Migrations/AppDbContextModelSnapshot.cs
- API/Program.cs

Pre-existing worktree changes were preserved.
