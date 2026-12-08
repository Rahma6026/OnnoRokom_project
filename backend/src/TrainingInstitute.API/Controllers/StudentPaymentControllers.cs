using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Application.Services;

namespace TrainingInstitute.API.Controllers;

[ApiController]
[Route("students")]
public sealed class StudentsController(
    AdmissionService admissionService,
    PaymentService paymentService,
    IValidator<CreateStudentAdmissionRequest> admissionValidator,
    IValidator<CreatePaymentRequest> paymentValidator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(StudentDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDetailDto>> CreateAdmission(
        [FromBody] CreateStudentAdmissionRequest request,
        CancellationToken ct)
    {
        await admissionValidator.ValidateAndThrowAsync(request, ct);
        var created = await admissionService.CreateAdmissionAsync(request, ct);
        return Created($"/students/{created.StudentId}", created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<StudentListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentListItemDto>>> List(
        [FromQuery] string? search,
        [FromQuery] long? branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await admissionService.SearchStudentsAsync(search, branchId, page, pageSize, ct);
        return Ok(result);
    }

    [HttpGet("{studentId:long}")]
    [ProducesResponseType(typeof(StudentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDetailDto>> GetDetails(long studentId, CancellationToken ct)
    {
        var details = await admissionService.GetStudentDetailsAsync(studentId, ct);
        return Ok(details);
    }

    [HttpPost("{studentId:long}/payments")]
    [ProducesResponseType(typeof(PaymentReceiptDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PaymentReceiptDto>> ReceivePayment(
        long studentId,
        [FromBody] CreatePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        await paymentValidator.ValidateAndThrowAsync(request, ct);
        var result = await paymentService.CollectPaymentAsync(studentId, request, idempotencyKey, ct);

        if (result.WasReplayed)
        {
            Response.Headers["X-Idempotency-Replayed"] = "true";
        }

        return StatusCode(result.StatusCode, result.Body);
    }
}

[ApiController]
[Route("payments")]
public sealed class PaymentsController(
    PaymentService paymentService,
    IValidator<ReversePaymentRequest> reverseValidator) : ControllerBase
{
    [HttpPost("{paymentId:long}/reversal")]
    [ProducesResponseType(typeof(PaymentReversalResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentReversalResponseDto>> ReversePayment(
        long paymentId,
        [FromBody] ReversePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        await reverseValidator.ValidateAndThrowAsync(request, ct);
        var result = await paymentService.ReversePaymentAsync(paymentId, request, idempotencyKey, ct);

        if (result.WasReplayed)
        {
            Response.Headers["X-Idempotency-Replayed"] = "true";
        }

        return StatusCode(result.StatusCode, result.Body);
    }
}
