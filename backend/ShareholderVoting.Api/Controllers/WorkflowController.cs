using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/workflow")]
[Authorize]
[Tags("Dashboard")]
public sealed class WorkflowController(WorkflowPolicyService workflowPolicyService) : ControllerBase
{
    [HttpGet("state-machines")]
    [ProducesResponseType(typeof(IReadOnlyCollection<WorkflowStateMachineResponse>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<WorkflowStateMachineResponse>> GetStateMachines()
    {
        return Ok(workflowPolicyService.Describe());
    }
}
