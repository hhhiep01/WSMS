using Application.Request.Asset;
using Application.Request.AssetComponent;
using Application.Request.AssetType;
using Application.Request.ComponentType;
using Application.Request.MaintenancePeriod;
using Application.Request.PriceItem;
using Application.Request.RepairAction;
using Application.Request.Role;
using Application.Request.Route;
using Application.Request.UserAccount;
using Application.Response.Asset;
using Application.Response.AssetComponent;
using Application.Response.AssetType;
using Application.Response.ComponentType;
using Application.Response.MaintenancePeriod;
using Application.Response.PriceItem;
using Application.Response.RepairAction;
using Application.Response.Role;
using Application.Response.Route;
using Application.Response.UserAccount;
using AutoMapper;
using Domain.Entity;

namespace Application.MyMapper;

public class MapperConfigurationsProfile : Profile
{
    public MapperConfigurationsProfile()
    {
        CreateMap<RepairRecord, Application.Response.RepairRecord.RepairRecordResponse>()
            .ForMember(d => d.DamageCauseName, o => o.MapFrom(s => s.DamageCause == null ? null : s.DamageCause.CauseName))
            .ForMember(d => d.Year, o => o.MapFrom(s => s.MaintenancePeriod.Year))
            .ForMember(d => d.Quarter, o => o.MapFrom(s => s.MaintenancePeriod.Quarter))
            .ForMember(d => d.PeriodStatus, o => o.MapFrom(s => s.MaintenancePeriod.Status))
            .ForMember(d => d.AssetSourceCode, o => o.MapFrom(s => s.Asset.SourceCode))
            .ForMember(d => d.AssetName, o => o.MapFrom(s => s.Asset.AssetName))
            .ForMember(d => d.RouteId, o => o.MapFrom(s => s.Asset.RouteId))
            .ForMember(d => d.RouteCode, o => o.MapFrom(s => s.Asset.Route.RouteCode))
            .ForMember(d => d.RouteName, o => o.MapFrom(s => s.Asset.Route.RouteName))
            .ForMember(d => d.ComponentName, o => o.MapFrom(s => s.ComponentType == null ? null : s.ComponentType.ComponentName))
            .ForMember(d => d.ComponentSpecification, o => o.MapFrom(s => s.ComponentType == null ? null : s.ComponentType.Specification))
            .ForMember(d => d.RepairActionName, o => o.MapFrom(s => s.RepairAction.ActionName))
            .ForMember(d => d.DocumentNumber, o => o.MapFrom(s => s.Document == null ? null : s.Document.DocumentNumber))
            .ForMember(d => d.DocumentName, o => o.MapFrom(s => s.Document == null ? null : s.Document.DocumentName))
            .ForMember(d => d.CreatedByName, o => o.MapFrom(s => s.CreatedByAccount.FullName))
            .ForMember(d => d.ModifiedByName, o => o.MapFrom(s => s.ModifiedByAccount == null ? null : s.ModifiedByAccount.FullName));
        CreateMap<Application.Request.RepairRecord.CreateRepairRecordRequest, RepairRecord>()
            .ForMember(d => d.DamageCause, o => o.Ignore())
            .ForMember(d => d.Cause, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Cause) ? null : s.Cause.Trim()))
            .ForMember(d => d.Note, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Note) ? null : s.Note.Trim()))
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.PriceItemId, o => o.Ignore())
            .ForMember(d => d.Unit, o => o.Ignore())
            .ForMember(d => d.UnitPriceSnapshot, o => o.Ignore())
            .ForMember(d => d.AmountSnapshot, o => o.Ignore())
            .ForMember(d => d.CreatedBy, o => o.Ignore())
            .ForMember(d => d.CreatedDate, o => o.Ignore())
            .ForMember(d => d.ModifiedBy, o => o.Ignore())
            .ForMember(d => d.ModifiedDate, o => o.Ignore())
            .ForMember(d => d.IsDeleted, o => o.Ignore())
            .ForMember(d => d.MaintenancePeriod, o => o.Ignore())
            .ForMember(d => d.Asset, o => o.Ignore())
            .ForMember(d => d.RepairAction, o => o.Ignore())
            .ForMember(d => d.ComponentType, o => o.Ignore())
            .ForMember(d => d.PriceItem, o => o.Ignore())
            .ForMember(d => d.Document, o => o.Ignore())
            .ForMember(d => d.CreatedByAccount, o => o.Ignore())
            .ForMember(d => d.ModifiedByAccount, o => o.Ignore());
        CreateMap<Application.Request.RepairRecord.UpdateRepairRecordRequest, RepairRecord>()
            .ForMember(d => d.DamageCause, o => o.Ignore())
            .ForMember(d => d.Cause, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Cause) ? null : s.Cause.Trim()))
            .ForMember(d => d.Note, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Note) ? null : s.Note.Trim()))
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.PriceItemId, o => o.Ignore())
            .ForMember(d => d.Unit, o => o.Ignore())
            .ForMember(d => d.UnitPriceSnapshot, o => o.Ignore())
            .ForMember(d => d.AmountSnapshot, o => o.Ignore())
            .ForMember(d => d.CreatedBy, o => o.Ignore())
            .ForMember(d => d.CreatedDate, o => o.Ignore())
            .ForMember(d => d.ModifiedBy, o => o.Ignore())
            .ForMember(d => d.ModifiedDate, o => o.Ignore())
            .ForMember(d => d.IsDeleted, o => o.Ignore())
            .ForMember(d => d.MaintenancePeriod, o => o.Ignore())
            .ForMember(d => d.Asset, o => o.Ignore())
            .ForMember(d => d.RepairAction, o => o.Ignore())
            .ForMember(d => d.ComponentType, o => o.Ignore())
            .ForMember(d => d.PriceItem, o => o.Ignore())
            .ForMember(d => d.Document, o => o.Ignore())
            .ForMember(d => d.CreatedByAccount, o => o.Ignore())
            .ForMember(d => d.ModifiedByAccount, o => o.Ignore());
        CreateMap<Document, Application.Response.Document.DocumentResponse>()
            .ForMember(d => d.CreatedByName, o => o.MapFrom(s => s.CreatedByAccount.FullName));
        CreateMap<Application.Request.Document.CreateDocumentRequest, Document>()
            .ForMember(d => d.DocumentNumber, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.DocumentNumber) ? null : s.DocumentNumber.Trim()))
            .ForMember(d => d.DocumentName, o => o.MapFrom(s => s.DocumentName.Trim()))
            .ForMember(d => d.Note, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Note) ? null : s.Note.Trim()))
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.FilePath, o => o.Ignore())
            .ForMember(d => d.CreatedBy, o => o.Ignore())
            .ForMember(d => d.CreatedDate, o => o.Ignore())
            .ForMember(d => d.ModifiedBy, o => o.Ignore())
            .ForMember(d => d.ModifiedDate, o => o.Ignore())
            .ForMember(d => d.IsDeleted, o => o.Ignore())
            .ForMember(d => d.CreatedByAccount, o => o.Ignore());
        CreateMap<Application.Request.Document.UpdateDocumentRequest, Document>()
            .ForMember(d => d.DocumentNumber, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.DocumentNumber) ? null : s.DocumentNumber.Trim()))
            .ForMember(d => d.DocumentName, o => o.MapFrom(s => s.DocumentName.Trim()))
            .ForMember(d => d.Note, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Note) ? null : s.Note.Trim()))
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.FilePath, o => o.Ignore())
            .ForMember(d => d.CreatedBy, o => o.Ignore())
            .ForMember(d => d.CreatedDate, o => o.Ignore())
            .ForMember(d => d.ModifiedBy, o => o.Ignore())
            .ForMember(d => d.ModifiedDate, o => o.Ignore())
            .ForMember(d => d.IsDeleted, o => o.Ignore())
            .ForMember(d => d.CreatedByAccount, o => o.Ignore());
        CreateMap<PriceItem, PriceItemResponse>()
            .ForMember(dest => dest.RepairActionCode, opt => opt.MapFrom(src =>
                src.RepairAction.ActionCode))
            .ForMember(dest => dest.RepairActionName, opt => opt.MapFrom(src =>
                src.RepairAction.ActionName));
        CreateMap<CreatePriceItemRequest, PriceItem>()
            .ForMember(dest => dest.Unit, opt => opt.MapFrom(src =>
                src.Unit.Trim()))
            .ForMember(dest => dest.UnitPrice, opt => opt.MapFrom(src =>
                src.UnitPrice!.Value))
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.RepairAction, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdatePriceItemRequest, PriceItem>()
            .ForMember(dest => dest.Unit, opt => opt.MapFrom(src =>
                src.Unit.Trim()))
            .ForMember(dest => dest.UnitPrice, opt => opt.MapFrom(src =>
                src.UnitPrice!.Value))
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.RepairAction, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<RepairAction, RepairActionResponse>()
            .ForMember(dest => dest.AssetTypeName, opt => opt.MapFrom(src =>
                src.AssetType == null ? null : src.AssetType.TypeName));
        CreateMap<CreateRepairActionRequest, RepairAction>()
            .ForMember(dest => dest.ActionCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.ActionCode)))
            .ForMember(dest => dest.ActionName, opt => opt.MapFrom(src =>
                src.ActionName.Trim()))
            .ForMember(dest => dest.DefaultUnit, opt => opt.MapFrom(src =>
                NormalizeOptional(src.DefaultUnit)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.AssetType, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateRepairActionRequest, RepairAction>()
            .ForMember(dest => dest.ActionCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.ActionCode)))
            .ForMember(dest => dest.ActionName, opt => opt.MapFrom(src =>
                src.ActionName.Trim()))
            .ForMember(dest => dest.DefaultUnit, opt => opt.MapFrom(src =>
                NormalizeOptional(src.DefaultUnit)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.AssetType, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<MaintenancePeriod, MaintenancePeriodResponse>()
            .ForMember(dest => dest.CreatedByName, opt => opt.MapFrom(src =>
                src.CreatedByAccount.FullName ?? src.CreatedByAccount.Email));
        CreateMap<CreateMaintenancePeriodRequest, MaintenancePeriod>()
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByAccount, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateMaintenancePeriodRequest, MaintenancePeriod>()
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByAccount, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<AssetComponent, AssetComponentResponse>()
            .ForMember(dest => dest.AssetCode, opt => opt.MapFrom(src =>
                src.Asset.SourceCode))
            .ForMember(dest => dest.AssetName, opt => opt.MapFrom(src =>
                src.Asset.AssetName))
            .ForMember(dest => dest.ComponentGroup, opt => opt.MapFrom(src =>
                src.ComponentType.ComponentGroup))
            .ForMember(dest => dest.ComponentName, opt => opt.MapFrom(src =>
                src.ComponentType.ComponentName))
            .ForMember(dest => dest.Specification, opt => opt.MapFrom(src =>
                src.ComponentType.Specification))
            .ForMember(dest => dest.DefaultUnit, opt => opt.MapFrom(src =>
                src.ComponentType.DefaultUnit));
        CreateMap<CreateAssetComponentRequest, AssetComponent>()
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Asset, opt => opt.Ignore())
            .ForMember(dest => dest.ComponentType, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateAssetComponentRequest, AssetComponent>()
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Asset, opt => opt.Ignore())
            .ForMember(dest => dest.ComponentType, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<Asset, AssetResponse>()
            .ForMember(dest => dest.RouteCode, opt => opt.MapFrom(src =>
                src.Route.RouteCode))
            .ForMember(dest => dest.RouteName, opt => opt.MapFrom(src =>
                src.Route.RouteName))
            .ForMember(dest => dest.AssetTypeName, opt => opt.MapFrom(src =>
                src.AssetType == null ? null : src.AssetType.TypeName));
        CreateMap<CreateAssetRequest, Asset>()
            .ForMember(dest => dest.SourceCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.SourceCode)))
            .ForMember(dest => dest.AssetName, opt => opt.MapFrom(src =>
                src.AssetName.Trim()))
            .ForMember(dest => dest.ManagementSymbol, opt => opt.MapFrom(src =>
                NormalizeOptional(src.ManagementSymbol)))
            .ForMember(dest => dest.QcvnCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.QcvnCode)))
            .ForMember(dest => dest.GisChainage, opt => opt.MapFrom(src =>
                NormalizeOptional(src.GisChainage)))
            .ForMember(dest => dest.GisBank, opt => opt.MapFrom(src =>
                NormalizeOptional(src.GisBank)))
            .ForMember(dest => dest.PortcoastChainage, opt => opt.MapFrom(src =>
                NormalizeOptional(src.PortcoastChainage)))
            .ForMember(dest => dest.PortcoastBank, opt => opt.MapFrom(src =>
                NormalizeOptional(src.PortcoastBank)))
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Route, opt => opt.Ignore())
            .ForMember(dest => dest.AssetType, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateAssetRequest, Asset>()
            .ForMember(dest => dest.SourceCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.SourceCode)))
            .ForMember(dest => dest.AssetName, opt => opt.MapFrom(src =>
                src.AssetName.Trim()))
            .ForMember(dest => dest.ManagementSymbol, opt => opt.MapFrom(src =>
                NormalizeOptional(src.ManagementSymbol)))
            .ForMember(dest => dest.QcvnCode, opt => opt.MapFrom(src =>
                NormalizeOptional(src.QcvnCode)))
            .ForMember(dest => dest.GisChainage, opt => opt.MapFrom(src =>
                NormalizeOptional(src.GisChainage)))
            .ForMember(dest => dest.GisBank, opt => opt.MapFrom(src =>
                NormalizeOptional(src.GisBank)))
            .ForMember(dest => dest.PortcoastChainage, opt => opt.MapFrom(src =>
                NormalizeOptional(src.PortcoastChainage)))
            .ForMember(dest => dest.PortcoastBank, opt => opt.MapFrom(src =>
                NormalizeOptional(src.PortcoastBank)))
            .ForMember(dest => dest.Note, opt => opt.MapFrom(src =>
                NormalizeOptional(src.Note)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Route, opt => opt.Ignore())
            .ForMember(dest => dest.AssetType, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<ComponentType, ComponentTypeResponse>();
        CreateMap<CreateComponentTypeRequest, ComponentType>()
            .ForMember(dest => dest.ComponentGroup, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.ComponentGroup)
                    ? null
                    : src.ComponentGroup.Trim()))
            .ForMember(dest => dest.ComponentName, opt => opt.MapFrom(src =>
                src.ComponentName.Trim()))
            .ForMember(dest => dest.Specification, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.Specification)
                    ? null
                    : src.Specification.Trim()))
            .ForMember(dest => dest.DefaultUnit, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.DefaultUnit)
                    ? null
                    : src.DefaultUnit.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateComponentTypeRequest, ComponentType>()
            .ForMember(dest => dest.ComponentGroup, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.ComponentGroup)
                    ? null
                    : src.ComponentGroup.Trim()))
            .ForMember(dest => dest.ComponentName, opt => opt.MapFrom(src =>
                src.ComponentName.Trim()))
            .ForMember(dest => dest.Specification, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.Specification)
                    ? null
                    : src.Specification.Trim()))
            .ForMember(dest => dest.DefaultUnit, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.DefaultUnit)
                    ? null
                    : src.DefaultUnit.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<AssetType, AssetTypeResponse>();
        CreateMap<CreateAssetTypeRequest, AssetType>()
            .ForMember(dest => dest.TypeCode, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.TypeCode) ? null : src.TypeCode.Trim()))
            .ForMember(dest => dest.TypeName, opt => opt.MapFrom(src => src.TypeName.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateAssetTypeRequest, AssetType>()
            .ForMember(dest => dest.TypeCode, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.TypeCode) ? null : src.TypeCode.Trim()))
            .ForMember(dest => dest.TypeName, opt => opt.MapFrom(src => src.TypeName.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<Role, RoleResponse>();
        CreateMap<CreateRoleRequest, Role>()
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description == null ? null : src.Description.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.UserAccounts, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateRoleRequest, Role>()
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description == null ? null : src.Description.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.UserAccounts, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<Route, RouteResponse>();
        CreateMap<CreateRouteRequest, Route>()
            .ForMember(dest => dest.RouteCode, opt => opt.MapFrom(src => src.RouteCode.Trim()))
            .ForMember(dest => dest.RouteName, opt => opt.MapFrom(src => src.RouteName.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateRouteRequest, Route>()
            .ForMember(dest => dest.RouteCode, opt => opt.MapFrom(src => src.RouteCode.Trim()))
            .ForMember(dest => dest.RouteName, opt => opt.MapFrom(src => src.RouteName.Trim()))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

        CreateMap<UserAccount, UserAccountResponse>();
        CreateMap<CreateUserAccountRequest, UserAccount>()
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email.Trim()))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName == null ? null : src.FullName.Trim()))
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
            .ForMember(dest => dest.MustChangePassword, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordChangedAt, opt => opt.Ignore())
            .ForMember(dest => dest.TokenVersion, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginAt, opt => opt.Ignore())
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Role, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        CreateMap<UpdateUserAccountRequest, UserAccount>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
            .ForMember(dest => dest.MustChangePassword, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordChangedAt, opt => opt.Ignore())
            .ForMember(dest => dest.TokenVersion, opt => opt.Ignore())
            .ForMember(dest => dest.LastLoginAt, opt => opt.Ignore())
            .ForMember(dest => dest.Role, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
