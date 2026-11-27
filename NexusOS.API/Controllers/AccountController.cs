using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexusOS.BLL.Interfaces;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : Controller
    {
        #region Infrastructure

        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        [HttpPost(nameof(Authentication))]
        [EnableRateLimiting(AppConstants.AuthPolicy)]
        public async Task<ActionResult<APIResults<string>>> Authentication([FromBody] UserModel user)
        {
            var result = await _accountService.Auth(user);
            return Ok(result);
        }

        [HttpPost(nameof(SendOTP))]
        [EnableRateLimiting(AppConstants.SendOtpPolicy)]
        public async Task<ActionResult<APIResults<bool>>> SendOTP([FromBody] MailModel mail)
        {
            var result = await _accountService.SendOTP(mail);
            return Ok(result);
        }

        [HttpPatch(nameof(ResetPassword))]
        [EnableRateLimiting(AppConstants.AuthPolicy)]
        public async Task<ActionResult<APIResults<bool>>> ResetPassword([FromBody] UserModel user)
        {
            var result = await _accountService.ResetPass(user);
            return Ok(result);
        }

        [HttpPost(nameof(ValidateOtp))]
        [EnableRateLimiting(AppConstants.AuthPolicy)]
        public async Task<ActionResult<APIResults<bool>>> ValidateOtp([FromBody] OTPModel otp)
        {
            var result = await _accountService.ValidateOtp(otp);
            return Ok(result);
        }

        [HttpGet(nameof(GetMyAccess))]
        [Authorize]
        public async Task<ActionResult<APIResults<UserAccessModel>>> GetMyAccess()
        {
            var result = await _accountService.GetMyAccess();
            return Ok(result);
        }

        #endregion
    }
}
