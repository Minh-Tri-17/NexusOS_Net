using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationTemplateController : BaseController<INotificationTemplateService, NotificationTemplate, NotificationTemplateModel>
    {
        #region Infrastructure

        public NotificationTemplateController(INotificationTemplateService service) : base(service)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
