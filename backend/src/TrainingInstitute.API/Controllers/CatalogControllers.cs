using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Application.Services;

namespace TrainingInstitute.API.Controllers;

[ApiController]
[Route("programs")]
public sealed class ProgramsController(
    ProgramCatalogService programService,
    IValidator<CreateProgramRequest> createValidator,
    IValidator<AddCoursesToProgramRequest> addCoursesValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProgramDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProgramDto>>> GetAll(CancellationToken ct)
    {
        var programs = await programService.GetAllProgramsAsync(ct);
        return Ok(programs);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProgramDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProgramDto>> Create([FromBody] CreateProgramRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var created = await programService.CreateProgramAsync(request, ct);
        return Created($"/programs/{created.Id}", created);
    }

    [HttpPost("{programId:long}/courses")]
    [ProducesResponseType(typeof(ProgramDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProgramDto>> AddCourses(
        long programId,
        [FromBody] AddCoursesToProgramRequest request,
        CancellationToken ct)
    {
        await addCoursesValidator.ValidateAndThrowAsync(request, ct);
        var updated = await programService.AddCoursesToProgramAsync(programId, request, ct);
        return Ok(updated);
    }
}

[ApiController]
[Route("courses")]
public sealed class CoursesController(
    ProgramCatalogService programService,
    IValidator<UpdateCourseFeeRequest> updateValidator) : ControllerBase
{
    [HttpPatch("{courseId:long}")]
    [ProducesResponseType(typeof(CourseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> UpdateFee(
        long courseId,
        [FromBody] UpdateCourseFeeRequest request,
        CancellationToken ct)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var updated = await programService.UpdateCourseFeeAsync(courseId, request, ct);
        return Ok(updated);
    }
}
