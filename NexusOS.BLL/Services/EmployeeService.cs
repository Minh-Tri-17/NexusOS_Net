using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class EmployeeService : BaseService<Employee, EmployeeModel>, IEmployeeService
    {
        #region Infrastructure

        private readonly IStorageService _storageService;

        public EmployeeService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IStorageService storageService) : base(context, currentUser, localizer)
        {
            _storageService = storageService;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<bool>> Update(EmployeeModel request)
        {
            if (request == null)
                return await base.Update(request!);

            string? oldPhoto = null;
            if (request.Id != Guid.Empty)
            {
                oldPhoto = await _dbSet.AsNoTracking()
                    .Where(s => s.Id == request.Id)
                    .Select(s => s.Photo)
                    .FirstOrDefaultAsync();
            }

            var result = await base.Update(request);

            if (result.IsSuccess
                && !string.IsNullOrWhiteSpace(oldPhoto)
                && !string.Equals(oldPhoto, request.Photo, StringComparison.OrdinalIgnoreCase))
            {
                await _storageService.DeleteFileAsync(oldPhoto);
            }

            return result;
        }

        public override async Task<APIResults<bool>> HardDelete(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
                return await base.HardDelete(ids!);

            var oldPhotos = await _dbSet.AsNoTracking()
                .Where(s => ids.Contains(s.Id) && !string.IsNullOrEmpty(s.Photo))
                .Select(s => s.Photo)
                .ToListAsync();

            var result = await base.HardDelete(ids);

            if (result.IsSuccess)
            {
                foreach (var photo in oldPhotos)
                {
                    await _storageService.DeleteFileAsync(photo);
                }
            }

            return result;
        }

        protected override IQueryable<EmployeeModel> ProjectToModel(IQueryable<Employee> query)
        {
            return query.Select(s => new EmployeeModel
            {
                Id = s.Id,
                DepartmentId = s.DepartmentId,
                JobTitleId = s.JobTitleId,
                StoreId = s.StoreId,
                CountryId = s.CountryId,
                ProvinceId = s.ProvinceId,
                WardId = s.WardId,
                EmployeeCode = s.EmployeeCode,
                EmployeeName = s.EmployeeName,
                Gender = s.Gender,
                DateOfBirth = s.DateOfBirth,
                Address = s.Address,
                PhoneNumber = s.PhoneNumber,
                Email = s.Email,
                IdentityNumber = s.IdentityNumber,
                HireDate = s.HireDate,
                TerminationDate = s.TerminationDate,
                EmploymentStatus = s.EmploymentStatus,
                IsMultiStore = s.IsMultiStore,
                Photo = s.Photo,
                HealthInsuranceNumber = s.HealthInsuranceNumber,
                SocialInsuranceNumber = s.SocialInsuranceNumber,
                BankAccountNumber = s.BankAccountNumber,
                BankName = s.BankName,
                EducationLevel = s.EducationLevel,
                TaxCode = s.TaxCode,
                EmergencyContactName = s.EmergencyContactName,
                EmergencyContactPhone = s.EmergencyContactPhone,
                Note = s.Note,
                CreatedAt = s.CreatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedAt = s.UpdatedAt,
                UpdatedBy = s.UpdatedBy,

                CountryName = s.Country != null && s.Country.IsDelete != true
                    ? s.Country.CountryName : null,
                ProvinceName = s.Province != null && s.Province.IsDelete != true
                    ? s.Province.ProvinceName : null,
                WardName = s.Ward != null && s.Ward.IsDelete != true
                    ? s.Ward.WardName : null,
                JobTitleName = s.JobTitle != null && s.JobTitle.IsDelete != true
                    ? s.JobTitle.JobTitleName : null,
                DepartmentName = s.Department != null && s.Department.IsDelete != true
                    ? s.Department.DepartmentName : null,
                ManagerName = s.Department != null && s.Department.Manager != null && s.Department.Manager.IsDelete != true
                    ? s.Department.Manager.EmployeeName : null,
                ContractName = s.Contracts
                    .Where(c => c.IsDelete != true && c.ContractTypeId != null)
                    .OrderByDescending(c => c.StartDate ?? c.CreatedAt)
                    .Select(c => c.ContractName)
                    .FirstOrDefault(),
                ContractTypeName = s.Contracts
                    .Where(c => c.IsDelete != true && c.ContractTypeId != null)
                    .OrderByDescending(c => c.StartDate ?? c.CreatedAt)
                    .Select(c => c.ContractType!.ContractTypeName)
                    .FirstOrDefault()
            });
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
