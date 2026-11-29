using System.ComponentModel.DataAnnotations;
using DataAccess.Models;
using Services;
using Services.Dtos;
using Services.Summaries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize]
[Route("api/ITSRPAPI")]
public class ITSRPAPIController : ControllerBase
{
    private readonly AuthenticationService _authentication;
    private readonly RequestService _requests;
    private readonly SummaryService _summaries;

    public ITSRPAPIController(AuthenticationService authentication, RequestService requests, SummaryService summaries)
    {
        _authentication = authentication;
        _requests = requests;
        _summaries = summaries;
    }

    // These values come from the validated JWT, never from the request body or query string.
    private string CurrentUserName => User.FindFirst("sub")!.Value;
    private bool IsAdmin => User.IsInRole(RoleNames.Admin);

    [AllowAnonymous]
    [HttpPost("Authenticate")]
    public async Task<ActionResult<LoginResponse>> Authenticate(LoginRequest login)
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(await _authentication.AuthenticateAsync(login));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet("GetAllRequest")]
    public async Task<ActionResult<List<RequestResponse>>> GetAllRequest()
    {
        return Ok(await _requests.GetAllAsync());
    }

    [HttpGet("GetRequestByuserName")]
    public async Task<ActionResult<List<RequestResponse>>> GetRequestByUN(
        [FromQuery, Required, StringLength(20)] string userName)
    {
        return Ok(await _requests.GetByUserAsync(userName.Trim(), CurrentUserName, IsAdmin));
    }

    [Authorize(Roles = RoleNames.User)]
    [HttpPost("CreateNewSerRequest")]
    public async Task<ActionResult<RequestResponse>> Post(CreateRequest input)
    {
        RequestResponse request = await _requests.CreateAsync(input, CurrentUserName);
        return CreatedAtAction(nameof(GetRequestById), new { reqId = request.RequestId }, request);
    }

    [HttpGet("GetRequestById")]
    public async Task<ActionResult<RequestResponse>> GetRequestById(
        [FromQuery, Range(1, int.MaxValue)] int reqId)
    {
        return Ok(await _requests.GetByIdAsync(reqId, CurrentUserName, IsAdmin));
    }

    [Authorize(Roles = RoleNames.User)]
    [HttpPost("reopen")]
    public async Task<ActionResult<RequestResponse>> ReOpenRequest(ReopenRequest input)
    {
        return Ok(await _requests.ReopenAsync(input, CurrentUserName));
    }

    [HttpGet("GetUser")]
    public async Task<ActionResult<UserResponse>> GetUser(
        [FromQuery, Required, StringLength(20)] string userName)
    {
        return Ok(await _authentication.GetUserAsync(userName.Trim(), CurrentUserName, IsAdmin));
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("CloseRequest")]
    public async Task<ActionResult<RequestResponse>> CloseRequest(
        [FromQuery, Range(1, int.MaxValue)] int id)
    {
        return Ok(await _requests.CloseAsync(id));
    }

    [Authorize(Roles = RoleNames.User)]
    [HttpDelete("Delete")]
    public async Task<IActionResult> Delete([FromQuery, Range(1, int.MaxValue)] int id)
    {
        await _requests.DeleteAsync(id, CurrentUserName);
        return Ok(new { message = "Service request deleted successfully." });
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet("GetSummary")]
    public async Task<ActionResult<SummaryResponse>> GetSummary(
        [FromQuery, Required, StringLength(20)] string userName)
    {
        // Azure calls can take time. Stop the call if the browser disconnects.
        return Ok(await _summaries.GetSummaryAsync(userName.Trim(), HttpContext.RequestAborted));
    }
}
