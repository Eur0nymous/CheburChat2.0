using FluentValidation;
using CheburChat.Donain;  // ← или Donain

namespace CheburChat.Application.Validators
{
    public class UserValidator : AbstractValidator<User>  // ← Domain.User
    {
        public UserValidator()
        {
            RuleFor(u => u.UserName)
                .NotEmpty().WithMessage("Имя пользователя обязательно")
                .MaximumLength(25).WithMessage("Максимальная длина 25 символов")
                .MinimumLength(3).WithMessage("Минимальная длина 3 символа");

            RuleFor(u => u.Email)
                .EmailAddress().WithMessage("Некорректный формат Email (должен содержать @)")
                .When(u => !string.IsNullOrEmpty(u.Email));

            RuleFor(u => u.Bio)
                .MaximumLength(500).WithMessage("Максимальная длина Bio 500 символов")
                .When(u => !string.IsNullOrEmpty(u.Bio));
        }
    }
}