# RepairRecord Reporting / Aggregation APIs

## Scope and architecture

Read-only reporting and XLSX export over existing RepairRecords. No persisted report,
financial recalculation or frontend changes. DamageCause is a separate master-data
addition documented in DamageCause.md.

Flow: RepairReportController -> IRepairReportService / RepairReportService ->
UnitOfWork.RepairRecords -> existing RepairRecordRepository (report partial file) ->
EF Core/PostgreSQL projection/aggregation -> existing ApiResponse / PagedResult.

Dedicated report request/response DTOs do not depend on create/update contracts.
Queries belong to the existing entity repository; no parallel read-repository architecture.
Existing master services, ownership enforcement and seed/import behavior remain unchanged.

## Authorization decision

All four endpoints (including export) allow ADMIN and USER. ADMIN reports system-wide; USER reports only
RepairRecords whose CreatedBy equals their authenticated Account.Id. Anonymous requests
receive 401; unsupported roles remain excluded by the existing authorization mechanism.
Existing USER own-record CRUD/list remains unchanged.

RepairReportService resolves ADMIN using HttpContext.User.IsInRole("ADMIN") and obtains
the USER account ID from the existing IClaimService.GetUserClaim().Id (UserId claim),
matching RepairRecordService. JWT authentication and AccountSecurityMiddleware continue
validating the account, role and token version. Missing identity never falls back to
global access. The repository receives an explicit ownerId: null only for ADMIN.

ApplyReportFilters applies CreatedBy == ownerId for USER together with all report
filters, before counts, distinct assets, unit sums, amount sums, projections, paging
and route grouping. All four endpoints share this query. No creator filter is exposed;
unknown CreatedBy/CreatedById/UserId/CreatorId/Role query parameters are ignored and
cannot override authenticated ownership. ADMIN has no existing creator filter to retain.

A USER with no matching records receives 200: zero summary metrics, quantityByUnit=[],
empty paginated details (totalCount=0), and by-route=[].

## Endpoints

| Method / route | Result inside ApiResponse | Permission |
| --- | --- | --- |
| GET /api/repair-records/report/summary | RepairReportSummaryResponse | ADMIN global / USER own |
| GET /api/repair-records/report/details | PagedResult<RepairReportDetailItem> | ADMIN global / USER own |
| GET /api/repair-records/report/by-route | RepairReportByRouteItem[] | ADMIN global / USER own |
| GET /api/repair-records/report/export | XLSX binary file (no JSON wrapper) | ADMIN global / USER own |

No POST/PUT/PATCH/DELETE report endpoints. Existing {id:guid} CRUD routes do not conflict
with the report routes.

The three JSON reports return HTTP 200 with:

```json
{
  "statusCode": "OK",
  "isSuccess": true,
  "errorMessage": null,
  "result": {}
}
```

Result differs by endpoint as above. Existing middleware/controller error wrapper is
preserved: statusCode may be an enum string or middleware numeric value, isSuccess,
errorMessage, result. Invalid filters return 400. Authentication errors can have empty
bodies depending on the existing JWT/authorization path.

## Shared filter contract

RepairReportQueryRequest extends the existing PagedQueryRequest.

| Parameter | Validation / behavior |
| --- | --- |
| Year | Optional integer, 1..9999, filters MaintenancePeriod.Year |
| Quarter | Optional integer, 1..4, filters MaintenancePeriod.Quarter |
| PeriodId | Optional UUID |
| RouteId | Optional UUID, filters Asset.RouteId |
| AssetId | Optional UUID |
| RepairActionId | Optional UUID |
| ComponentTypeId | Optional UUID |
| DocumentId | Optional UUID |
| Search | Optional, <=200 when nonblank; trimmed case-insensitive substring |
| PageNumber | Default 1, >=1 |
| PageSize | Default 10, 1..100 |

Optional UUIDs may be omitted but cannot be Guid.Empty; malformed GUIDs fail binding.
Syntactically valid IDs that do not exist return empty data, not 404.
All supplied filters combine with AND, including PeriodId plus Year/Quarter.
Conflicting period/year/quarter filters therefore return empty results.
No CreatedBy, dynamic sort or PeriodStatus report query parameter.

Search matches Asset.SourceCode, Asset.AssetName, RepairAction.ActionName, Cause,
Document.DocumentNumber, using the current RepairRecord search style.
No accent normalization or broad full-text search added.

The same private ApplyReportFilters IQueryable builder feeds summary, details,
by-route and export. It excludes RepairRecord.IsDeleted but does not exclude history because a
related Asset/Action/Component is inactive. OPEN and LOCKED records are both reportable.
No redundant Year/Quarter/RouteId column was added.

PageNumber/PageSize only limit web detail rows. Summary, by-route and export use the full matching
scope, regardless of page parameters. Paging values are still validated because the
endpoints share the same query DTO.

## Summary

```json
{
  "totalRecords": 4,
  "totalAssets": 2,
  "totalRoutes": 2,
  "totalAmount": 480050,
  "quantityByUnit": [
    { "unit": "cái", "quantity": 5 },
    { "unit": "m²", "quantity": 4 }
  ]
}
```

- TotalRecords: SQL COUNT of matching records.
- TotalAssets: SQL COUNT DISTINCT AssetId, not row count.
- TotalRoutes: SQL COUNT DISTINCT Asset.RouteId in the same filtered, owner-scoped query.
  RouteId omitted means ALL matching routes; supplied means one route. No 0/ALL sentinel.
- TotalAmount: SQL SUM AmountSnapshot.
- QuantityByUnit: SQL GROUP BY the stored RepairRecord.Unit, SUM RepairRecord.Quantity.
- There is deliberately no cross-unit TotalQuantity.
- Unit groups are ordered by Unit using database ordering.
- Units are grouped as stored; no conversion/normalization merges m²/m2 or other labels.

Empty scope returns totalRecords=0, totalAssets=0, totalRoutes=0, totalAmount=0, quantityByUnit=[].
The summary DTO does not echo filter metadata.

## Detailed report

Exact JSON field names:

repairRecordId, periodId, year, quarter, periodStatus,
routeId, routeCode, routeName,
assetId, assetSourceCode, assetName, managementSymbol, qcvnCode,
componentTypeId, componentName, componentSpecification,
repairActionId, repairActionCode, repairActionName,
cause, quantity, unit, unitPriceSnapshot, amountSnapshot,
documentId, documentNumber, documentName, documentDate,
note, createdBy, createdByName, createdDate.

GUIDs are strings. Optional component/document/source-code/description fields return
normal nulls, never the string "NULL".
DocumentDate is DateOnly/date serialized YYYY-MM-DD.
CreatedDate follows the existing yyyy-MM-dd HH:mm:ss Vietnam-time converter.
The report uses the existing CreatedDate naming rather than inventing CreatedAt.
No raw entities/account credentials/file binary are returned.

Paginates using existing PagedResult fields:
items, totalCount, pageNumber, pageSize, totalPages, hasPreviousPage, hasNextPage.
An out-of-range page returns items=[] with the actual totalCount.
Offset arithmetic uses long before multiplication to avoid int wraparound.

Deterministic ascending order:
MaintenancePeriod.Year -> Quarter -> RouteCode -> AssetName -> Asset.SourceCode ->
RepairRecord.CreatedDate -> RepairRecord.Id.
No user-supplied SQL ordering.

The reusable ProjectReportDetails IQueryable projection selects only report fields.
Export uses this same projection and deterministic ordering, without Skip/Take.

## Route aggregation

Each item:
routeId, routeCode, routeName, totalRecords, totalAssets, totalAmount.

Group by route identity/display fields through Asset.Route.
Within each route, distinct assets are counted; multiple repairs on one asset do not
inflate TotalAssets. Sum uses AmountSnapshot. No mixed-unit quantity field.
Only routes with matching records appear, sorted RouteCode then RouteId.
Output is an unpaginated array; an empty scope returns [].

Per-action and per-asset aggregation endpoints were deliberately deferred: summary,
per-unit totals, route aggregation and detailed rows cover the requested MVP.
No BI framework or speculative extra endpoints were added.

## Snapshot / decimal correctness

Financial and unit values come exclusively from RepairRecord:
Unit, UnitPriceSnapshot, AmountSnapshot.
No report query joins PriceItem to resolve current price or updates a record.
TotalAmount is SUM(AmountSnapshot), not SUM(Quantity * current price).
Detail Quantity is RepairRecord.Quantity, never AssetComponent.Quantity.

Quantity, prices, amounts and aggregate sums are decimal, not float/double.
Reporting does not introduce further rounding or numeric(18,2) truncation of totals.
JSON uses the existing numeric serialization; large decimal values remain subject to
the existing JavaScript Number precision limitation for consumers.

Descriptive route/asset/action/component/document values remain live relationships,
not new name snapshots. Changing master descriptions or reassigning an Asset's route
can change historical grouping/display, but not stored financial/unit snapshots.

## Query efficiency / consistency

- Counts, DISTINCT, SUM and GROUP BY execute in PostgreSQL before materialization.
- Details use SQL projection, Skip/Take and a count query.
- No full matching RepairRecord list is loaded for in-memory aggregation.
- No per-row related-entity queries (N+1).
- Summary uses two aggregate SELECTs; detail uses count plus one page SELECT (or count
  only for a page beyond the result set); by-route uses one grouped SELECT.
- Summary and detail use short read-only REPEATABLE READ transactions, providing a
  consistent DB snapshot across their constituent queries. PostgreSQL READ ONLY is
  explicitly set. Transactions do not save entities or modify database schema.
- Different HTTP requests do not share a snapshot. If writes/master changes occur
  between calls, summary/details/groups can reflect different committed moments.
  For unchanged data and equal filters their totals match, verified by tests.

## Database / indexes

Reporting itself requires no schema or index change. The customer DamageCause feature
adds migration 20260911073351_AddDamageCauses (see DamageCause.md).
Existing FK indexes cover RepairRecord PeriodId/AssetId/RepairActionId/CreatedBy and
other relationships. Assets already has indexes beginning with RouteId;
MaintenancePeriods has the Year/Quarter index. No measured plan justified another index.
The pinned EF tool was restored. The latest migration was applied to development;
the pre-existing RepairRecord history remained unchanged. EF confirms no pending model changes.

## Verification

- Full solution build: success, 0 warnings, 0 errors.
- Integration runner build: success, 0 warnings, 0 errors.
- API startup/DI: success.
- 415 report integration assertions/HTTP checks passed, using real ADMIN and USER tokens.
- 103 RepairRecord CRUD/business regression checks passed (blank cause test updated for the new required selection/custom rule).
- 1,298 customer-change checks passed: DamageCause, cause snapshots, three-route totals,
  ownership, exports for all filters, workbook/API reconciliation, native numeric/date
  cells, blank nullable cells, formula safety, financial snapshots and exact decimal XML.
- Swagger: all three paths, query parameters and concrete wrapped result DTO schemas;
  DocumentDate schema is date. RepairReportOperationFilter documents ApiResponse.result
  without changing the common runtime response wrapper.
- git diff --check: no whitespace errors; existing LF/CRLF notices only.

Report tests cover two routes, repeated Asset IDs, Q3/Q4 and another year, unit groups,
snapshot preservation after a real PriceItem update, inactive master data/LOCKED period
history, deleted-record exclusion, null relationships, all relation filters, keyword
search, contradictory/unknown filters, empty summaries, page boundaries/large offsets,
summary/detail/route reconciliation, ADMIN/USER/anonymous permissions, invalid queries,
Swagger schemas and unchanged persisted records after report reads.

Fixtures use an unused year and generated IDs, not changes to existing business
records/prices. All report fixtures and three test USER accounts were removed. CRUD regression fixtures
were also cleaned. Test price updates apply only to the newly created fixture PriceItem.

The existing standalone integration runner supports reporting mode:

```powershell
# Configure the same DEVELOPMENT database and running API; never production.
$env:REPAIR_TEST_CONNECTION = '<development connection string>'
$env:REPAIR_TEST_ADMIN_EMAIL = '<development admin email>'
$env:REPAIR_TEST_ADMIN_PASSWORD = '<development admin password>'
$env:REPAIR_TEST_REPORTS = '1'
dotnet run --project tests/RepairRecord.IntegrationTests
```

REPAIR_TEST_URL optionally overrides http://localhost:5141.
Unset REPAIR_TEST_REPORTS to run the existing CRUD regression mode.

## Remaining reporting decisions / gaps

- No cross-owner reporting leak was observed in the tested scenarios. This is not a
  full authentication penetration test; unsupported-role tokens were not separately
  generated. Existing JWT/account validation and ADMIN,USER role gate remain in place.
- Per-action/per-asset aggregation is deferred, not missing data in the detail rows.
- Clean two-sheet XLSX export is implemented; no approved customer template or currency
  conversion exists. No snapshot token is shared across separate HTTP calls.
- Unit labels are exact stored labels; semantic unit equivalence needs a separate rule.
- Route-group output is unpaginated. Large deployments may later require group paging
  based on actual usage, not an arbitrary limit now.
- No production-scale query-plan/load benchmark was performed. Existing indexes were
  retained; leading-wildcard-style substring search may need measured optimization.
- Descriptive data is live. Immutable historical route/name grouping would require
  separately approved master-data/history changes.

## Files created by the initial reporting implementation

- API/Controller/RepairReportController.cs
- API/RepairReportOperationFilter.cs
- Application/Interface/IRepairReportService.cs
- Application/Services/RepairReportService.cs
- Application/Request/RepairReport/RepairReportQueryRequest.cs
- Application/Validator/Query/RepairReportQueryRequestValidator.cs
- Application/Response/RepairReport/RepairReportSummaryResponse.cs
- Application/Response/RepairReport/RepairReportQuantityByUnitItem.cs
- Application/Response/RepairReport/RepairReportDetailItem.cs
- Application/Response/RepairReport/RepairReportByRouteItem.cs
- Infrastructure/Repositories/RepairRecordRepository.Reports.cs
- tests/RepairRecord.IntegrationTests/RepairReportTests.cs
- docs/RepairRecordReporting.md

## Files modified by the initial reporting implementation

- API/Program.cs: report service DI and report Swagger operation filter.
- Application/Repository/IRepairRecordRepository.cs: read-only report query methods.
- Infrastructure/Repositories/RepairRecordRepository.cs: partial class declaration only;
  existing CRUD queries and mutation locks are unchanged.
- tests/RepairRecord.IntegrationTests/Program.cs: reporting test-mode entrypoint.

Other pre-existing working-tree changes were preserved.

## Previous ownership-scope update

This authorization update modifies only RepairReportController, RepairReportService,
IRepairRecordRepository report signatures, RepairRecordRepository.Reports,
RepairReportOperationFilter, RepairReportTests and this document. Request/response DTOs,
routes, wrappers, financial snapshots, database schema, CRUD and frontend are unchanged.

Security fixtures place USER A's two records and USER B's one record on the same asset,
route, year and quarter. ADMIN sees all three plus another ADMIN-owned record (four
overall). A sees two with totalAmount=180030; B sees one with totalAmount=300000;
ADMIN sees four with totalAmount=480050. All three endpoints are checked for each USER,
including an empty USER, exact IDs, distinct assets, per-unit quantities and route sums.
Search matching only B, all supported filters, spoofed creator/role parameters and
one-row paging (including totalCount/totalPages) are checked after ownership scoping.
Swagger descriptions explicitly document global ADMIN and own-record USER visibility.

## Excel export (customer update)

GET /api/repair-records/report/export accepts the same RepairReportQueryRequest.
Year, Quarter, PeriodId, RouteId, AssetId, RepairActionId, ComponentTypeId, DocumentId
and Search combine with AND. Pagination is ignored for exporting but still validated
normally (PageNumber >= 1, PageSize 1..100). Do not send RouteId=0 or ALL: omit it.

RepairReportService resolves the same OwnerId used by the JSON reports, then calls
GetReportExportAsync. The repository uses ApplyReportFilters, SummarizeAsync,
GroupByRouteAsync, OrderReportDetails and ProjectReportDetails. Summary, route groups
and all detail rows are read within ONE read-only REPEATABLE READ transaction. The
transaction ends before workbook formatting. No N+1 or independent export filter logic.

IRepairReportWorkbookWriter is an Application abstraction; its Infrastructure
implementation uses the already-installed ClosedXML 0.104.2, like the Excel seeder.
The controller only returns an ASP.NET File result (or a normal 400 error), never
generates the workbook or accesses DbContext.

The repository workbook is master-data input, not an approved export template.
The generated workbook therefore contains exactly two clean sheets:

- TONG HOP: year/quarter/route/owner scope and additional filters, totalRoutes,
  totalAssets, totalRecords, totalAmount, quantityByUnit and by-route table. TONG CONG
  uses summary values. Quarter display uses I/II/III/IV; persisted values stay numeric.
- CHI TIET: STT, year, quarter, route code/name, asset source code/name, component name/
  specification, historical Cause, repair action name, Quantity, Unit,
  UnitPriceSnapshot, AmountSnapshot, document number/name, creator name, created date,
  note. All matching rows are exported, regardless of the current UI page.

Null values are blank cells. Text is explicitly stored as text, not formulas.
Dates are native Excel date cells displayed dd/mm/yyyy hh:mm:ss in Vietnam time,
matching the existing API date convention. Headers are bold, tables bordered,
long text wrapped, widths set, detail header frozen and autofilter enabled.
Money uses #,##0.00; quantity uses #,##0.###. These are numeric cells, not money strings.

ClosedXML internally represents numbers as double. To avoid losing decimal digits
during generation, the writer creates styled numeric placeholders and then writes
the original invariant decimal literals directly to worksheet XML numeric values.
The test verifies 9007199254740993.01 survives exactly in XLSX XML. Excel's own
approximately 15-significant-digit calculation/display limit still applies on opening
or resaving; exact arbitrary-precision Excel arithmetic is not possible with numeric cells.

Unit, UnitPriceSnapshot, AmountSnapshot and Cause all come from RepairRecord snapshots,
never current PriceItem or DamageCause names. Descriptive master fields remain live.
Renaming a DamageCause or changing a PriceItem does not rewrite historical exports.

Successful download: HTTP 200, MIME
application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, Content-Disposition
attachment. Filename: BaoCaoSuaChua_{Year-or-TatCaNam}_Q{Quarter-or-ALL}[_{RouteGuidN}].xlsx.
Only numbers/Guid values enter the filename. Binary content is not JSON-wrapped.
Empty valid scope still returns a valid workbook with zero totals and header-only tables.
Anonymous: 401; ADMIN: global; USER: own records only, including aggregate totals.

Performance/design limits: in-memory ClosedXML is used as requested; no production
load benchmark or background jobs. Requests exceeding a sheet's row limit or a text
cell's 32,767-character limit fail explicitly with 400, never silently truncate data.
Large exports can still consume substantial memory below Excel's row ceiling; clients
should narrow year/quarter/route filters until deployment-specific limits are measured.

## Customer-change test runner

Use the existing development connection/admin credentials and running API, then:

```powershell
$env:REPAIR_TEST_REPORTS = ''
$env:REPAIR_TEST_CUSTOMER = '1'
dotnet run --project tests/RepairRecord.IntegrationTests
```

Fixtures are generated, not official customer data, and removed in FK order. The
customer suite tests ADMIN 3 routes/6 records/600, single Route B 1/3/200, USER A two
routes/3 records/150 and USER B two routes/3 records/450. Shared Route B does not leak
between owners. XLSX/API comparisons cover all business filters, spoofed owner/role
parameters, empty users/scopes and ignored paging. A 120000/240000 snapshot remains
unchanged after a real fixture PriceItem update to 130000.

Set REPAIR_TEST_MIGRATE=1 only on the intended development DB to run the guarded
migration/history check: it requires exactly the one pending AddDamageCauses migration,
captures history before/after and checks legacy DamageCauseId values stay null.
Unset that variable for normal tests; unset REPAIR_TEST_CUSTOMER for CRUD mode.
