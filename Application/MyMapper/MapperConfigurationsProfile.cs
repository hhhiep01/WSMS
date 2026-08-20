using Application.Request.CommonCriterion;
using Application.Request.EvaluationPeriod;
using Application.Request.Role;
using Application.Request.Organization;
using Application.Request.Task;
using Application.Request.UserAccount;
using Application.Request.WorkCategory;
using Application.Request.WorkTemplate;
using Application.Response.CommonCriterion;
using Application.Response.EvaluationPeriod;
using Application.Response.Role;
using Application.Response.Organization;
using Application.Response.Task;
using Application.Response.UserAccount;
using Application.Response.WorkCategory;
using Application.Response.WorkTemplate;
using AutoMapper;
using Domain.Entity;
using Domain.Enums;

namespace Application.MyMapper
{
    public class MapperConfigurationsProfile : Profile
    {
        public MapperConfigurationsProfile()
        {
            CreateMap<CommonCriterion, CommonCriterionResponse>()
                .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src => src.Organization != null ? src.Organization.Name : null))
                .ForMember(dest => dest.ParentCode, opt => opt.MapFrom(src => src.Parent != null ? src.Parent.Code : null));
            CreateMap<CreateCommonCriterionRequest, CommonCriterion>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Content, opt => opt.MapFrom(src => src.Content.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.Parent, opt => opt.Ignore())
                .ForMember(dest => dest.Children, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeeCriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateCommonCriterionRequest, CommonCriterion>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Content, opt => opt.MapFrom(src => src.Content.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.Parent, opt => opt.Ignore())
                .ForMember(dest => dest.Children, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeeCriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<Role, RoleResponse>();
            CreateMap<WorkCategory, WorkCategoryResponse>();
            CreateMap<CreateWorkCategoryRequest, WorkCategory>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.WorkTemplates, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateWorkCategoryRequest, WorkCategory>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.WorkTemplates, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<WorkTemplate, WorkTemplateResponse>();
            CreateMap<CreateWorkTemplateRequest, WorkTemplate>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.WorkCategory, opt => opt.Ignore())
                .ForMember(dest => dest.Tasks, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateWorkTemplateRequest, WorkTemplate>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.WorkCategory, opt => opt.Ignore())
                .ForMember(dest => dest.Tasks, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<EvaluationPeriod, EvaluationPeriodResponse>();
            CreateMap<CreateEvaluationPeriodRequest, EvaluationPeriod>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.PeriodType, opt => opt.MapFrom(src => src.PeriodType!.Value))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status!.Value))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.Tasks, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeeCriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeePeriodResults, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateEvaluationPeriodRequest, EvaluationPeriod>()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.PeriodType, opt => opt.MapFrom(src => src.PeriodType!.Value))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status!.Value))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.Tasks, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeeCriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.EmployeePeriodResults, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<Organization, OrganizationResponse>()
                .ForMember(dest => dest.ParentName, opt => opt.MapFrom(src => src.Parent == null ? null : src.Parent.Name));
            CreateMap<CreateOrganizationRequest, Organization>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Parent, opt => opt.Ignore())
                .ForMember(dest => dest.Children, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserAccounts, opt => opt.Ignore())
                .ForMember(dest => dest.EvaluationPeriods, opt => opt.Ignore())
                .ForMember(dest => dest.WorkCategories, opt => opt.Ignore())
                .ForMember(dest => dest.CommonCriteria, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateOrganizationRequest, Organization>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
                .ForMember(dest => dest.Parent, opt => opt.Ignore())
                .ForMember(dest => dest.Children, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserAccounts, opt => opt.Ignore())
                .ForMember(dest => dest.EvaluationPeriods, opt => opt.Ignore())
                .ForMember(dest => dest.WorkCategories, opt => opt.Ignore())
                .ForMember(dest => dest.CommonCriteria, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<CreateRoleRequest, Role>()
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code.Trim()))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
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
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserAccounts, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());

            CreateMap<UserAccount, UserAccountResponse>();
            CreateMap<CreateUserAccountRequest, UserAccount>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
                .ForMember(dest => dest.MustChangePassword, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordChangedAt, opt => opt.Ignore())
                .ForMember(dest => dest.TokenVersion, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.EmailVerifications, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedTasks, opt => opt.Ignore())
                .ForMember(dest => dest.ReceivedTasks, opt => opt.Ignore())
                .ForMember(dest => dest.UploadedEvidences, opt => opt.Ignore())
                .ForMember(dest => dest.PerformedEvaluations, opt => opt.Ignore())
                .ForMember(dest => dest.CriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.PeriodResults, opt => opt.Ignore())
                .ForMember(dest => dest.ReviewedPeriodResults, opt => opt.Ignore())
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
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.EmailVerifications, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedTasks, opt => opt.Ignore())
                .ForMember(dest => dest.ReceivedTasks, opt => opt.Ignore())
                .ForMember(dest => dest.UploadedEvidences, opt => opt.Ignore())
                .ForMember(dest => dest.PerformedEvaluations, opt => opt.Ignore())
                .ForMember(dest => dest.CriterionScores, opt => opt.Ignore())
                .ForMember(dest => dest.PeriodResults, opt => opt.Ignore())
                .ForMember(dest => dest.ReviewedPeriodResults, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<WorkTask, TaskResponse>()
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));
            CreateMap<CreateTaskRequest, WorkTask>()
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ExpectedOutput, opt => opt.Ignore())
                .ForMember(dest => dest.WorkType, opt => opt.Ignore())
                .ForMember(dest => dest.CompletedDate, opt => opt.Ignore())
                .ForMember(dest => dest.BaseScore, opt => opt.Ignore())
                .ForMember(dest => dest.DifficultyPercent, opt => opt.Ignore())
                .ForMember(dest => dest.ProgressPercent, opt => opt.Ignore())
                .ForMember(dest => dest.ResultDescription, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.Period, opt => opt.Ignore())
                .ForMember(dest => dest.WorkTemplate, opt => opt.Ignore())
                .ForMember(dest => dest.Assigner, opt => opt.Ignore())
                .ForMember(dest => dest.Assignee, opt => opt.Ignore())
                .ForMember(dest => dest.Evidences, opt => opt.Ignore())
                .ForMember(dest => dest.Evaluations, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
            CreateMap<UpdateTaskRequest, WorkTask>()
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => Enum.Parse<WorkTaskStatus>(src.Status.Trim(), true)))
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedBy, opt => opt.Ignore())
                .ForMember(dest => dest.Period, opt => opt.Ignore())
                .ForMember(dest => dest.WorkTemplate, opt => opt.Ignore())
                .ForMember(dest => dest.Assigner, opt => opt.Ignore())
                .ForMember(dest => dest.Assignee, opt => opt.Ignore())
                .ForMember(dest => dest.Evidences, opt => opt.Ignore())
                .ForMember(dest => dest.Evaluations, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore());
        }
    }
}
