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

        public override async Task<APIResults<LeaveRequestModel>> GetOne(Guid id)
        {
            var result = await base.GetOne(id);
            if (result.IsSuccess && result.Result != null)
            {
                await PopulateMonthlyTotalDaysAsync(new List<LeaveRequestModel> { result.Result });
            }

            return result;
        }

        public override async Task<APIResults<PagingResults<LeaveRequestModel>>> GetPaging(FilterModel filter)
        {
            var result = await base.GetPaging(filter);
            if (result.IsSuccess && result.Result != null && result.Result.Items.Count > 0)
            {
                await PopulateMonthlyTotalDaysAsync(result.Result.Items);
            }

            return result;
        }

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

        private async Task PopulateMonthlyTotalDaysAsync(List<LeaveRequestModel> items)
        {
            var targets = items
                .Where(x => x.EmployeeId.HasValue && x.StartDate.HasValue)
                .Select(x => (EmployeeId: x.EmployeeId!.Value, Year: x.StartDate!.Value.Year, Month: x.StartDate!.Value.Month))
                .Distinct()
                .ToList();

            // Không có dòng nào đủ thông tin nhân viên & ngày bắt đầu thì gán mặc định 0 ngày (Normal)
            if (targets.Count == 0)
            {
                foreach (var item in items)
                {
                    item.MonthlyTotalDays = 0m;
                    item.MonthlyCapPercent = 0;
                    item.MonthlyCapStatus = LeaveCapStatus.Normal.ToString();
                }

                return;
            }

            // Xác định biên thời gian bao trùm toàn bộ các tháng cần tính [minMonthStart, maxMonthNextStart)
            // Dùng mốc đầu tháng kế tiếp (nhỏ hơn) để bao trọn cả các đơn có giờ/phút trong ngày cuối tháng
            var employeeIds = targets.Select(x => x.EmployeeId).Distinct().ToList();
            var minMonthStart = targets.Min(x => new DateTime(x.Year, x.Month, 1));
            var maxMonthNextStart = targets.Max(x => new DateTime(x.Year, x.Month, 1)).AddMonths(1);

            var employeeRequests = await _dbSet.AsNoTracking()
                .Where(x => x.IsDelete != true
                    && x.EmployeeId.HasValue && employeeIds.Contains(x.EmployeeId.Value)
                    && x.StartDate.HasValue && x.StartDate.Value < maxMonthNextStart
                    && (x.EndDate == null ? x.StartDate.Value >= minMonthStart : x.EndDate.Value >= minMonthStart))
                .Select(x => new
                {
                    EmployeeId = x.EmployeeId!.Value,
                    StartDate = x.StartDate!.Value,
                    x.EndDate,
                    x.TotalDays,
                    x.ApprovalStatus
                })
                .ToListAsync();

            var validRequestsByEmployee = employeeRequests
                .Where(x => !string.Equals(x.ApprovalStatus, ApprovalStatus.Rejected.ToString(), StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(x.ApprovalStatus, ApprovalStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
                .GroupBy(x => x.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var monthlyTotals = new Dictionary<(Guid EmployeeId, int Year, int Month), decimal>();

            foreach (var target in targets)
            {
                if (!validRequestsByEmployee.TryGetValue(target.EmployeeId, out var reqs))
                {
                    monthlyTotals[target] = 0m;
                    continue;
                }

                var monthStart = new DateTime(target.Year, target.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                decimal total = 0m;

                foreach (var req in reqs)
                {
                    // Chuẩn hóa về phần ngày; nếu EndDate trống hoặc nhỏ hơn StartDate thì coi như nghỉ trong ngày StartDate
                    var start = req.StartDate.Date;
                    var end = (req.EndDate ?? req.StartDate).Date;
                    if (end < start)
                        end = start;

                    // Bỏ qua đơn không giao với tháng đang xét
                    if (start > monthEnd || end < monthStart)
                        continue;

                    if (start >= monthStart && end <= monthEnd)
                    {
                        // Đơn nằm trọn trong tháng: ưu tiên TotalDays để giữ chính xác ngày lẻ (vd: 0.5 ngày)
                        total += req.TotalDays.HasValue && req.TotalDays.Value > 0
                            ? req.TotalDays.Value : (decimal)((end - start).Days + 1);
                    }
                    else
                    {
                        // Đơn vắt ngang 2 tháng: cắt (clamp) phần ngày rơi vào đúng tháng đang xét
                        var clampedStart = start < monthStart ? monthStart : start;
                        var clampedEnd = end > monthEnd ? monthEnd : end;
                        total += (decimal)((clampedEnd - clampedStart).Days + 1);
                    }
                }

                monthlyTotals[target] = total;
            }

            foreach (var item in items)
            {
                if (item.EmployeeId.HasValue && item.StartDate.HasValue)
                {
                    var key = (item.EmployeeId.Value, item.StartDate.Value.Year, item.StartDate.Value.Month);
                    item.MonthlyTotalDays = monthlyTotals.GetValueOrDefault(key, 0m);
                }
                else
                {
                    item.MonthlyTotalDays = 0m;
                }

                item.MonthlyCapPercent = AppConstants.MonthlyLeaveCapDays > 0m
                    ? Math.Min(100, (int)Math.Round(item.MonthlyTotalDays / AppConstants.MonthlyLeaveCapDays * 100m, MidpointRounding.AwayFromZero))
                    : 0;

                var capStatus = item.MonthlyTotalDays > AppConstants.MonthlyLeaveCapDays
                    ? LeaveCapStatus.Exceeded
                    : item.MonthlyTotalDays >= AppConstants.MonthlyLeaveWarningDays
                        ? LeaveCapStatus.Warning
                        : LeaveCapStatus.Normal;

                item.MonthlyCapStatus = capStatus.ToString();
            }
        }

        #endregion
    }
}
