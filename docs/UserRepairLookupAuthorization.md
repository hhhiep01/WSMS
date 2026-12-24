# USER RepairRecord lookup authorization

Production-code changes are authorization attributes only in RouteController,
AssetController, AssetComponentController, AssetTypeController and ComponentTypeController.
Each now allows ADMIN,USER at controller level and explicitly requires ADMIN on
POST/PUT/DELETE. No DTO, query, service, schema, frontend or report-ownership change.

New USER GET permissions (list and /{id:guid} detail):

- /api/routes
- /api/assets
- /api/asset-components
- /api/asset-types
- /api/component-types

MaintenancePeriod, RepairAction, Document, DamageCause and PriceItem already allowed
USER GET and retain their existing authorization. Account and Role management stay
ADMIN-only. DamageCause retains active-only USER lookup; other query semantics are
unchanged. Use IsActive=true where supported when choosing active master data.

Required filter chain verified over HTTP:

1. GET /api/routes?Search=...&IsActive=true
2. GET /api/assets?RouteId=...&AssetTypeId=...&IsActive=true
3. GET /api/asset-components?AssetId=... (also supports ComponentTypeId)
4. GET /api/component-types?IsActive=true and detail for component status
5. GET /api/maintenance-periods?Year=...&Quarter=3&Status=OPEN
6. GET /api/repair-actions?AssetTypeId=...&IsActive=true
7. GET /api/damage-causes?IsActive=true and /api/documents
8. GET /api/price-items?RepairActionId=...&Year=...
9. POST /api/repair-records with identifiers selected from those USER GET responses

The inspected FE RepairRecordForm uses usePriceItemForActionYear for preview, which
calls the existing PriceItem list filtered by action/year. PriceItem read access was
already granted, so no new PriceItem authorization or preview endpoint was added.
RepairRecordService still derives authoritative pricing on the server.

Verification runner: REPAIR_TEST_LOOKUPS=1, with the existing REPAIR_TEST_CONNECTION,
REPAIR_TEST_ADMIN_EMAIL, REPAIR_TEST_ADMIN_PASSWORD and optional REPAIR_TEST_URL.
Run dotnet run --no-build --no-restore --project tests/RepairRecord.IntegrationTests.
Unset REPAIR_TEST_LOOKUPS to run other regression modes.

244 authorization checks passed using real ADMIN/USER login tokens. All ten master
fixtures were created through ADMIN HTTP; list/detail/update, applicable delete and
deactivate/reactivate operations were checked. USER direct POST/PUT/DELETE and spoofed
Role parameters are denied. MaintenancePeriod status PATCH and Document file POST
are denied too; nonexistent MaintenancePeriod DELETE returns 405, not write access.
Anonymous requests to existing lookup/mutation actions return 401. USER creation
and subsequent report returned the correct owner, component, cause and 240000 amount
snapshot. Generated fixtures were removed in FK order.

Regression results against the isolated updated API: 103 CRUD checks, 415 Reporting
checks and 1298 customer/DamageCause/Excel checks passed. Test runner build also
completed with 0 warnings/errors.

Full solution build succeeded with 0 warnings/errors using
dotnet build --no-restore -p:OutputPath=bin/LookupVerification/.
The ordinary output was locked by an already-running API, so verification used the
isolated build on port 5142 without stopping the existing API on port 5141.
Restart/rebuild the normal API to apply these attributes to that running instance.

Remaining FRONTEND blocker (inspected read-only, intentionally not modified):

- src/features/repair-records/pages/RepairRecordEditorPage.tsx blocks non-ADMIN users.
- hooks/useRepairFormLookups.ts enables supporting queries only for ADMIN.
- api/repairLookupApi.ts has ADMIN_LOOKUPS and rejects USER route/asset/component lookup.
- components/RepairLookupSelect.tsx disables those lookups for USER.
- List/detail pages still show the old lookup-authorization warning and restrict edit UI.

These client-side checks must be updated in a separate FE task to use the newly
available reads and existing own-record write permissions. Master-data management
screens must remain ADMIN-only. No Backend authorization blocker remains in the
tested main flow; existing active-data, OPEN-period and price-validation rules still apply.
