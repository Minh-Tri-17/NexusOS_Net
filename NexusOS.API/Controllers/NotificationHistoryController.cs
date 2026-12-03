using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationHistoryController : BaseController<INotificationHistoryService, NotificationHistory, NotificationHistoryModel>
    {
        #region Infrastructure

        public NotificationHistoryController(INotificationHistoryService service) : base(service)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
