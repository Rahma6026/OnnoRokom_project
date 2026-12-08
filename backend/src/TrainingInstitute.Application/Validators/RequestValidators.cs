using FluentValidation;
using TrainingInstitute.Application.DTOs;

namespace TrainingInstitute.Application.Validators;

public sealed class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Branch name is required.")
            .MaximumLength(150).WithMessage("Branch name must not exceed 150 characters.");

        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address must not exceed 300 characters.");
    }
}

public sealed class CourseInputItemValidator : AbstractValidator<CourseInputItem>
{
    public CourseInputItemValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Course name is required.")
            .MaximumLength(200).WithMessage("Course name must not exceed 200 characters.");

        RuleFor(x => x.CurrentFee)
            .GreaterThanOrEqualTo(0).WithMessage("Course fee must be 0 or greater.");
    }
}

public sealed class CreateProgramRequestValidator : AbstractValidator<CreateProgramRequest>
{
    public CreateProgramRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Program name is required.")
            .MaximumLength(200).WithMessage("Program name must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(x => x.Courses)
            .NotEmpty().WithMessage("At least one course is required when creating a program.");

        RuleForEach(x => x.Courses).SetValidator(new CourseInputItemValidator());
    }
}

public sealed class AddCoursesToProgramRequestValidator : AbstractValidator<AddCoursesToProgramRequest>
{
    public AddCoursesToProgramRequestValidator()
    {
        RuleFor(x => x.Courses)
            .NotEmpty().WithMessage("At least one course must be provided.");

        RuleForEach(x => x.Courses).SetValidator(new CourseInputItemValidator());
    }
}

public sealed class UpdateCourseFeeRequestValidator : AbstractValidator<UpdateCourseFeeRequest>
{
    public UpdateCourseFeeRequestValidator()
    {
        RuleFor(x => x.CurrentFee)
            .GreaterThanOrEqualTo(0).WithMessage("Course fee must be 0 or greater.");
    }
}

public sealed class CreateStudentAdmissionRequestValidator : AbstractValidator<CreateStudentAdmissionRequest>
{
    public CreateStudentAdmissionRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Student name is required.")
            .MaximumLength(150).WithMessage("Student name must not exceed 150 characters.");

        RuleFor(x => x.Mobile)
            .NotEmpty().WithMessage("Mobile number is required.")
            .MaximumLength(20).WithMessage("Mobile number must not exceed 20 characters.")
            .Matches(@"^[0-9+\-\s]{7,20}$").WithMessage("Mobile number format is invalid.");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("A valid branch must be selected.");

        RuleFor(x => x.ProgramId)
            .GreaterThan(0).WithMessage("A valid program must be selected.");

        RuleFor(x => x.CourseIds)
            .NotEmpty().WithMessage("At least one course must be selected.");

        RuleFor(x => x.DiscountPercentage)
            .InclusiveBetween(0m, 100m).WithMessage("Discount percentage must be between 0 and 100.")
            .Must(d => decimal.Round(d, 2) == d)
            .WithMessage("Discount percentage cannot have more than 2 decimal places.");
    }
}

public sealed class CreatePaymentRequestValidator : AbstractValidator<CreatePaymentRequest>
{
    public CreatePaymentRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("A valid receiving branch must be selected.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Payment amount must be a positive integer.");

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("Payment note must not exceed 500 characters.");
    }
}

public sealed class ReversePaymentRequestValidator : AbstractValidator<ReversePaymentRequest>
{
    public ReversePaymentRequestValidator()
    {
        RuleFor(x => x.Reason)
            .Must(r => !string.IsNullOrWhiteSpace(r))
            .WithMessage("A reversal reason is required.")
            .MaximumLength(500).WithMessage("Reversal reason must not exceed 500 characters.");
    }
}
