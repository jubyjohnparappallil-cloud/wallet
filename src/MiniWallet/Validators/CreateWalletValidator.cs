using FluentValidation;
using MiniWallet.DTOs;

namespace MiniWallet.Validators;

public class CreateWalletValidator : AbstractValidator<CreateWalletRequest>
{
    public CreateWalletValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters.");

        RuleFor(x => x.MobileNumber)
            .NotEmpty().WithMessage("Mobile number is required.")
            .Matches(@"^\+?[\d\s\-]{7,20}$").WithMessage("A valid mobile number is required.");

        RuleFor(x => x.InitialBalance)
            .GreaterThanOrEqualTo(0).When(x => x.InitialBalance.HasValue)
            .WithMessage("Initial balance cannot be negative.");
    }
}

public class CreditWalletValidator : AbstractValidator<CreditWalletRequest>
{
    public CreditWalletValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.ReferenceId)
            .NotEmpty().WithMessage("Reference ID is required.")
            .MaximumLength(100).WithMessage("Reference ID must not exceed 100 characters.");
    }
}

public class DebitWalletValidator : AbstractValidator<DebitWalletRequest>
{
    public DebitWalletValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.ReferenceId)
            .NotEmpty().WithMessage("Reference ID is required.")
            .MaximumLength(100).WithMessage("Reference ID must not exceed 100 characters.");
    }
}

public class TransferValidator : AbstractValidator<TransferRequest>
{
    public TransferValidator()
    {
        RuleFor(x => x.FromWalletId)
            .NotEmpty().WithMessage("From wallet ID is required.");

        RuleFor(x => x.ToWalletId)
            .NotEmpty().WithMessage("To wallet ID is required.");

        RuleFor(x => x)
            .Must(x => x.FromWalletId != x.ToWalletId)
            .WithMessage("Sender and receiver wallet cannot be the same.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.ReferenceId)
            .NotEmpty().WithMessage("Reference ID is required.")
            .MaximumLength(100).WithMessage("Reference ID must not exceed 100 characters.");
    }
}
