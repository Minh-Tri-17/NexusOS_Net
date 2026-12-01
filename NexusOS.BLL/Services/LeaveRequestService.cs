using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class LeaveRequestService : BaseService<LeaveRequest, LeaveRequestModel>, ILeaveRequestService
    {
        #region Infrastructure

        private readonly IStorageService _storageService;

        public LeaveRequestService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IStorageService storageService) : base(context, currentUser, localizer)
        {
            _storageService = storageService;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<bool>> Update(LeaveRequestModel request)
        {
            if (request == null)
                return await base.Update(request!);

            string? oldFileAttach = null;
            if (request.Id != Guid.Empty)
            {
                oldFileAttach = await _dbSet.AsNoTracking()
                    .Where(s => s.Id == request.Id)
                    .Select(s => s.FileAttach)
                    .FirstOrDefaultAsync();
            }

            var result = await base.Update(request);

            if (result.IsSuccess
                && !string.IsNullOrWhiteSpace(oldFileAttach)
                && !string.Equals(oldFileAttach, request.FileAttach, StringComparison.OrdinalIgnoreCase))
            {
                await _storageService.DeleteFileAsync(oldFileAttach);
            }

            return result;
        }

        public override async Task<APIResults<bool>> HardDelete(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
                return await base.HardDelete(ids!);

            var oldFiles = await _dbSet.AsNoTracking()
                .Where(s => ids.Contains(s.Id) && !string.IsNullOrEmpty(s.FileAttach))
                .Select(s => s.FileAttach)
                .ToListAsync();

            var result = await base.HardDelete(ids);

            if (result.IsSuccess)
            {
                foreach (var fileUrl in oldFiles)
                {
                    await _storageService.DeleteFileAsync(fileUrl);
                }
            }

            return result;
        }

        protected override IQueryable<LeaveRequestModel> ProjectToModel(IQueryable<LeaveRequest> query)
        {
            return query.Select(s => new LeaveRequestModel
            {
                Id = s.Id,
                EmployeeId = s.EmployeeId,
                LeaveTypeId = s.LeaveTypeId,
                LeaveRequestCode = s.LeaveRequestCode,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                TotalDays = s.TotalDays,
                Reason = s.Reason,
                FileAttach = s.FileAttach,
                ApprovalStatus = s.ApprovalStatus,
                Note = s.Note,
                CreatedAt = s.CreatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedAt = s.UpdatedAt,
                UpdatedBy = s.UpdatedBy,

                LeaveTypeName = s.LeaveType != null && s.LeaveType.IsDelete != true
                    ? s.LeaveType.LeaveTypeName : null,
                EmployeeName = s.Employee != null && s.Employee.IsDelete != true
                    ? s.Employee.EmployeeName : null,
                Photo = s.Employee != null && s.Employee.IsDelete != true
                    ? s.Employee.Photo : null
            });
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
