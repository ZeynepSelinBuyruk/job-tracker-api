using JobTracker.Api.Auth;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Applications;

[ApiController]
[Route("api/applications")]
public class ApplicationsController(ApplicationService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<ApplicationResponse>> List(
        [FromQuery] ApplicationQuery query, CancellationToken ct) =>
        service.ListAsync(User.GetUserId(), query, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApplicationResponse>> Get(Guid id, CancellationToken ct)
    {
        var application = await service.GetAsync(User.GetUserId(), id, ct);
        return application is null ? NotFound() : application;
    }

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IReadOnlyList<StatusChangeResponse>>> GetHistory(Guid id, CancellationToken ct)
    {
        var history = await service.GetHistoryAsync(User.GetUserId(), id, ct);
        return history is null ? NotFound() : Ok(history);
    }

    [HttpPost]
    [ProducesResponseType<ApplicationResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateApplicationRequest request, CancellationToken ct)
    {
        var application = await service.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = application.Id }, application);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApplicationResponse>> Update(
        Guid id, UpdateApplicationRequest request, CancellationToken ct)
    {
        var application = await service.UpdateAsync(User.GetUserId(), id, request, ct);
        return application is null ? NotFound() : application;
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ApplicationResponse>> ChangeStatus(
        Guid id, ChangeStatusRequest request, CancellationToken ct)
    {
        var application = await service.ChangeStatusAsync(User.GetUserId(), id, request.Status, ct);
        return application is null ? NotFound() : application;
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(User.GetUserId(), id, ct) ? NoContent() : NotFound();
}
