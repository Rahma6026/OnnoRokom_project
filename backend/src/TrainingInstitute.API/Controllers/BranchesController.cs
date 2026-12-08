using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Application.Services;

namespace TrainingInstitute.API.Controllers;

[ApiController]
[Route("branches")]
public sealed class BranchesController(
    BranchService branchService,
    ReportService reportService,
    IValidator<CreateBranchRequest> createValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BranchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetAll(CancellationToken ct)
    {
        var branches = await branchService.GetAllBranchesAsync(ct);
        return Ok(branches);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BranchDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BranchDto>> Create([FromBody] CreateBranchRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var created = await branchService.CreateBranchAsync(request, ct);
        return Created($"/branches/{created.Id}", created);
    }

    [HttpGet("{branchId:long}/collections")]
    [ProducesResponseType(typeof(DailyCollectionReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DailyCollectionReportDto>> GetDailyCollections(
        long branchId,
        [FromQuery] string? date,
        CancellationToken ct)
    {
        var report = await reportService.GetDailyCollectionReportAsync(branchId, date, ct);
        return Ok(report);
    }

    [HttpGet("{branchId:long}/dues")]
    [ProducesResponseType(typeof(BranchDueReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BranchDueReportDto>> GetBranchDues(
        long branchId,
        [FromQuery] long? programId,
        CancellationToken ct)
    {
        var report = await reportService.GetBranchDueReportAsync(branchId, programId, ct);
        return Ok(report);
    }

    [HttpGet("{branchId:long}/dashboard")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DashboardSummaryDto>> GetDashboardSummary(
        long branchId,
        [FromQuery] string? date,
        CancellationToken ct)
    {
        var summary = await reportService.GetDashboardSummaryAsync(branchId, date, ct);
        return Ok(summary);
    }
}
