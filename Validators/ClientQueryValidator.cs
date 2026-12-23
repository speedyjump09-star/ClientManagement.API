using ClientManagement.API.DTOs;
using FluentValidation;

namespace ClientManagement.API.Validators;

public class ClientQueryValidator : AbstractValidator<ClientQuery>
{
    private static readonly string[] SortFields = ["fullname", "email", "registrationdate"];
    private static readonly string[] SortDirections = ["asc", "desc"];

    public ClientQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);

        RuleFor(x => x.SortBy)
            .Must(s => SortFields.Contains(s!.ToLower()))
            .WithMessage("sortBy: fullName, email, registrationDate")
            .When(x => x.SortBy is not null);

        RuleFor(x => x.SortDir)
            .Must(s => SortDirections.Contains(s!.ToLower()))
            .WithMessage("sortDir: asc, desc")
            .When(x => x.SortDir is not null);

        RuleFor(x => x.RegisteredTo)
            .GreaterThanOrEqualTo(x => x.RegisteredFrom)
            .When(x => x.RegisteredFrom is not null && x.RegisteredTo is not null);
    }
}
