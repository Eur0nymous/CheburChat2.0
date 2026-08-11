using FluentValidation;
using CheburChat.Donain;

namespace CheburChat.Application.Validators
{
    public class PostValidator : AbstractValidator<Post>
    {
        public PostValidator()
        {
            RuleFor(p => p.Content)
                .NotEmpty().WithMessage("Содержание поста не может быть пустым")
                .MaximumLength(10000).WithMessage("Максимальная длина поста 10000 символов");

            RuleFor(p => p.Username)
                .NotEmpty().WithMessage("Имя пользователя обязательно")
                .MaximumLength(50).WithMessage("Максимальная длина имени 50 символов");
        }
    }
}