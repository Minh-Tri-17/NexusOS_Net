using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MailTemplateController : BaseController<IMailTemplateService, MailTemplate, MailTemplateModel>
    {
        #region Infrastructure

        public MailTemplateController(IMailTemplateService service) : base(service)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
