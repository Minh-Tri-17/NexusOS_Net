using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class CandidateService : BaseService<Candidate, CandidateModel>, ICandidateService
    {
        #region Infrastructure

        private readonly IStorageService _storageService;

        public CandidateService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IStorageService storageService) : base(context, currentUser, localizer)
        {
            _storageService = storageService;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<bool>> Update(CandidateModel request)
        {
            if (request == null)
                return await base.Update(request!);

            string? oldPhoto = null;
            string? oldFileAttach = null;

            if (request.Id != Guid.Empty)
            {
                var oldFiles = await _dbSet.AsNoTracking()
                    .Where(s => s.Id == request.Id)
                    .Select(s => new { s.Photo, s.FileAttach })
                    .FirstOrDefaultAsync();

                oldPhoto = oldFiles?.Photo;
                oldFileAttach = oldFiles?.FileAttach;
            }

            var result = await base.Update(request);

            if (result.IsSuccess)
            {
                if (!string.IsNullOrWhiteSpace(oldPhoto)
                    && !string.Equals(oldPhoto, request.Photo, StringComparison.OrdinalIgnoreCase))
                {
                    await _storageService.DeleteFileAsync(oldPhoto);
                }

                if (!string.IsNullOrWhiteSpace(oldFileAttach)
                    && !string.Equals(oldFileAttach, request.FileAttach, StringComparison.OrdinalIgnoreCase))
                {
                    await _storageService.DeleteFileAsync(oldFileAttach);
                }
            }

            return result;
        }

        public override async Task<APIResults<bool>> HardDelete(List<Guid> ids)
        {
            if (ids == null || ids.Count == 0)
                return await base.HardDelete(ids!);

            var oldFiles = new List<string>();
            var records = await _dbSet.AsNoTracking()
                .Where(s => ids.Contains(s.Id))
                .Select(s => new { s.Photo, s.FileAttach })
                .ToListAsync();

            foreach (var record in records)
            {
                if (!string.IsNullOrWhiteSpace(record.Photo))
                    oldFiles.Add(record.Photo);

                if (!string.IsNullOrWhiteSpace(record.FileAttach))
                    oldFiles.Add(record.FileAttach);
            }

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

        protected override IQueryable<CandidateModel> ProjectToModel(IQueryable<Candidate> query)
        {
            return query.OrderByDescending(s => s.IsBookmarked).Select(s => new CandidateModel
            {
                Id = s.Id,
                DepartmentId = s.DepartmentId,
                JobTitleId = s.JobTitleId,
                StoreId = s.StoreId,
                CandidateCode = s.CandidateCode,
                CandidateName = s.CandidateName,
                Gender = s.Gender,
                Photo = s.Photo,
                Email = s.Email,
                PhoneNumber = s.PhoneNumber,
                WorkLocation = s.WorkLocation,
                IsBookmarked = s.IsBookmarked,
                Stage = s.Stage,
                AppliedDate = s.AppliedDate,
                ExpectedSalary = s.ExpectedSalary,
                ExperienceYears = s.ExperienceYears,
                MatchScore = s.MatchScore,
                Skills = s.Skills,
                FileAttach = s.FileAttach,
                InterviewerNote = s.InterviewerNote,
                Note = s.Note,
                CreatedAt = s.CreatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedAt = s.UpdatedAt,
                UpdatedBy = s.UpdatedBy,

                DepartmentName = s.Department != null && s.Department.IsDelete != true
                    ? s.Department.DepartmentName : null,
                JobTitleName = s.JobTitle != null && s.JobTitle.IsDelete != true
                    ? s.JobTitle.JobTitleName : null
            });
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
