using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CandidateController : BaseController<ICandidateService, Candidate, CandidateModel>
    {
        #region Infrastructure

        public CandidateController(ICandidateService candidateService) : base(candidateService)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
