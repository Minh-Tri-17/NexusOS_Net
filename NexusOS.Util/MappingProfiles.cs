using AutoMapper;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.Util
{
    public class MappingProfiles : Profile
    {
        public MappingProfiles()
        {
            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatCountry, CatCountryModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatProvince, CatProvinceModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatWard, CatWardModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatDepartment, CatDepartmentModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatLeaveType, CatLeaveTypeModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatOvertimeType, CatOvertimeTypeModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatContractType, CatContractTypeModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<CatJobTitle, CatJobTitleModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Employee, EmployeeModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Leave, LeaveModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Overtime, OvertimeModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<User, UserModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Contract, ContractModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<UserRole, UserRoleModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Role, RoleModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<RolePermission, RolePermissionModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<Candidate, CandidateModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<MailHistory, MailHistoryModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<MailTemplate, MailTemplateModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<NotificationHistory, NotificationHistoryModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<NotificationTemplate, NotificationTemplateModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));

            // Khi cập nhật (map từ model → entity nhưng bỏ 3 field)
            CreateMap<SystemSetting, SystemSettingModel>().ReverseMap()
                .ForMember(dest => dest.CreatedBy, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.CreatedAt, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true))
                .ForMember(dest => dest.IsDelete, opt => opt.Condition((src, dest, srcMember, destMember, context) => !context.Items.TryGetValue(AppConstants.IgnoreAuditFields, out var ignore) || ignore is not true));
        }
    }
}
