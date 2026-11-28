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

        public CandidateService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer) : base(context, currentUser, localizer)
        {

        }

        #endregion

        #region Default Operations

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
