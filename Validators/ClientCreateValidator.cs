using ClientManagement.API.Data;
using ClientManagement.API.DTOs;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ClientManagement.API.Validators;

public class ClientCreateValidator : AbstractValidator<ClientCreateDto>
{
    public ClientCreateValidator(AppDbContext db)
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Email)
            .MustAsync(async (email, ct) =>
                !await db.Clients.AnyAsync(c => c.Email == email, ct))
            .WithMessage("Client with this email already exists")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Phone)
            .NotEmpty()
            .Matches(@"^\+380\d{9}$")
            .WithMessage("Phone must match +380XXXXXXXXX");
    }
}
