using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MailHistoryController : BaseController<IMailHistoryService, MailHistory, MailHistoryModel>
    {
        #region Infrastructure

        public MailHistoryController(IMailHistoryService service) : base(service)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
