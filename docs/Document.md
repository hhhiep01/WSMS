# Document module

## Architecture and scope

Follows the existing Controller -> Service -> UnitOfWork/Repository -> EF Core architecture.
Uses AutoMapper, FluentValidation, ApiResponse, PagedResult, IClaimService, VietnamTime,
existing authorization middleware and exception middleware. No RepairRecord or other
business module was implemented or changed.

## Fields and database decisions

Table: Documents (same PascalCase table convention as MaintenancePeriods).

| Entity / JSON | Database | Rules |
| --- | --- | --- |
| Id / id | Id, uuid | Generated primary key |
| DocumentNumber / documentNumber | document_number, varchar(100) | Optional, trimmed, blank becomes null; NOT unique |
| DocumentDate / documentDate | document_date, date | Optional DateOnly; JSON YYYY-MM-DD, no timezone conversion |
| DocumentName / documentName | document_name, varchar(255) | Required, nonblank, trimmed |
| FilePath / filePath | file_path, text | Optional generated storage key; not accepted in metadata requests |
| Note / note | note, text | Optional, trimmed, blank becomes null |
| CreatedBy / createdBy | created_by, uuid NOT NULL | Current authenticated account; FK Users.Id, delete RESTRICT |
| CreatedDate / createdDate | created_at, timestamptz NOT NULL | Server-generated using existing audit convention |
| ModifiedBy / ModifiedDate | modified_by / modified_at | Existing Base audit fields, set on metadata/file update |
| IsDeleted | is_deleted | Inherited Base field, default false; CRUD deletion is physical |

No existing Document unique constraint was found; none was invented.
CreatedByName is mapped from account FullName. No account navigation, password or hash
is returned. The response uses createdDate, not createdAt, consistent with current DTOs.
CreatedBy and CreatedDate cannot be edited through create/update requests.
Unknown JSON fields follow the existing framework behavior (ignored).

## APIs and permissions

| Method and path | ADMIN | USER |
| --- | --- | --- |
| GET /api/documents | Yes | Yes |
| GET /api/documents/{id} | Yes | Yes |
| POST /api/documents | Yes | No |
| PUT /api/documents/{id} | Yes | No |
| DELETE /api/documents/{id} | Yes | No |
| POST /api/documents/{id}/file | Yes | No |
| GET /api/documents/{id}/file | Yes | Yes |

Create/update metadata is JSON: documentNumber, documentDate, documentName, note.
Create returns ApiResponse with result.id. Update is full replacement of editable
metadata; omitted optional fields become null. Existing file and creator are preserved.

List query: Search (case-insensitive number OR title substring), PageNumber, PageSize,
DateFrom, DateTo. Uses existing paging validation/defaults (1/10) and PagedResult.
Date bounds are inclusive; undated documents are excluded when a date bound is supplied.
DateTo must not precede DateFrom. Sort: CreatedDate descending, then Id.
Invalid dates are rejected by model binding; lengths and blank names by FluentValidation.

Success metadata responses use ApiResponse/HTTP 200. Missing records/files return 404,
validation failures 400, concurrent file changes 409. Anonymous requests get 401;
USER mutations get 403 through existing authorization. Unhandled storage/DB failures
use existing exception middleware. Download success returns a stream, not a JSON wrapper.

## Files

FILE MODE: Existing upload/storage reused successfully.

Reuses IFileStorageService, LocalFileStorageService and FileStorageOptions. No new storage
provider, hard-coded physical path, static public URL or cloud subsystem was added.
Upload/replace uses multipart/form-data field file, after metadata creation.
Stored value is documents/{generated-guid}.{extension}, not a client-supplied path.

Checks nonempty content, configured MaxFileSizeMb (default 20 MB), and configured
AllowedExtensions (default pdf/doc/docx/xls/xlsx/jpg/jpeg/png, case-insensitive).
The host/reverse proxy's request body limit also applies.
Downloads are authenticated attachments with application/octet-stream and generated
filename. Original filename/content type are not persisted because the approved
Document schema has no such fields. There is no public inline-view URL.

Replacement uploads the new file, saves its reference, then removes the old file.
DB-save failures attempt to remove the new file. FilePath is an EF concurrency token
to reject competing file replacements/deletes without adding a business field.
Physical deletion commits DB removal before file cleanup, so an FK rejection cannot
destroy the referenced file. Cleanup failures are logged without falsely reporting
an already committed DB change as failed.

## Migration and verification

Migration: 20260908042947_AddDocuments, applied to configured development database.
Creates Documents only, with nullable number/date/file/note, required creator/name/audit,
Users FK RESTRICT and nonunique indexes on creator/date.
No pending EF model changes. Full solution build: 0 warnings, 0 errors.
dotnet test --no-build --no-restore exits successfully; no existing test project found.

tests/Document.Api.Tests.ps1 passed 60 real HTTP/assertion checks against development:
ADMIN CRUD; blank/overlong names/numbers; invalid date; optional fields; duplicate number;
trimming; spoofed audit/path fields; list/search/paging/date filtering; missing IDs;
USER reads and forbidden mutations; anonymous rejection; missing/empty/disallowed/
oversized files; upload/replacement/download bytes; physical file cleanup; Swagger
multipart and date schemas. API startup also verified service DI.
Temporary Documents, files and USER account were removed by the test.

Rerun against a development instance only:

    $env:DOCUMENT_TEST_ADMIN_EMAIL = '<development admin email>'
    $env:DOCUMENT_TEST_ADMIN_PASSWORD = '<development admin password>'
    ./tests/Document.Api.Tests.ps1 -StorageRoot '<configured local storage root>'

StorageRoot is optional (enables disk cleanup assertions); UploadLimitMb defaults to 20
and should match current configuration.

## Remaining limitations

- Existing storage validates extension, not file signatures or malware. Downloads are
  forced attachments; production scanning/content validation is not introduced here.
- DB and local disk are not a distributed transaction. Process crashes, partial writes
  inside the existing upload service, or failed cleanup can leave orphan files. Failed
  cleanup is logged; no background reconciler/retry subsystem was added.
- Failure injection for disk/DB outages and simultaneous-request stress tests was not
  performed; normal replacement/delete cleanup was verified.
- Future RepairRecord.DocumentId must configure its own restrictive FK. Document does
  not yet depend on RepairRecord. No status/deactivation lifecycle was introduced.
- Existing development exception responses can include internal details; unchanged.

## Files created

- Domain/Entity/Document.cs
- Application/Repository/IDocumentRepository.cs
- Application/Interface/IDocumentService.cs
- Application/Services/DocumentService.cs
- Application/Request/Document/CreateDocumentRequest.cs
- Application/Request/Document/UpdateDocumentRequest.cs
- Application/Request/Document/DocumentQueryRequest.cs
- Application/Request/Document/UploadDocumentFileRequest.cs
- Application/Response/Document/DocumentResponse.cs
- Application/Validator/Document/CreateDocumentRequestValidator.cs
- Application/Validator/Document/UpdateDocumentRequestValidator.cs
- Application/Validator/Query/DocumentQueryRequestValidator.cs
- Infrastructure/Repositories/DocumentRepository.cs
- Infrastructure/Configuration/DocumentConfig.cs
- Infrastructure/Migrations/20260908042947_AddDocuments.cs
- Infrastructure/Migrations/20260908042947_AddDocuments.Designer.cs
- API/Controller/DocumentController.cs
- tests/Document.Api.Tests.ps1
- docs/Document.md

## Files modified for integration

- Application/IUnitOfWork.cs
- Application/MyMapper/MapperConfigurationsProfile.cs
- Infrastructure/UnitOfWork.cs
- Infrastructure/AppDbContext.cs
- Infrastructure/Migrations/AppDbContextModelSnapshot.cs
- API/Program.cs

Pre-existing changes to other modules in the working tree were preserved.
