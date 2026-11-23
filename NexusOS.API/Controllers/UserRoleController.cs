using Microsoft.AspNetCore.Mvc;
using NexusOS.API.Filters;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(Permissions.User)]
    public class UserRoleController : BaseController<IUserRoleService, UserRole, UserRoleModel>
    {
        #region Infrastructure

        public UserRoleController(IUserRoleService UserRoleService) : base(UserRoleService)
        {

        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        #endregion
    }
}
