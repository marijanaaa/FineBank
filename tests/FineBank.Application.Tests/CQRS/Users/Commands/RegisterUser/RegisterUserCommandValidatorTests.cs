using FineBank.Application.CQRS.Users.Commands.RegisterUser;

namespace FineBank.Application.Tests.CQRS.Users.Commands.RegisterUser;

[TestFixture]
[TestOf(typeof(RegisterUserCommandValidator))]
public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Test]
    public void Given_ValidCommand_When_Validated_Then_IsValid()
    {
        var command = new RegisterUserCommand("Ana Smith", "ana@example.com", "123456789012");

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.True);
    }

    [TestCase("", "ana@example.com", "123456789012", "FullName")]
    [TestCase("  ", "ana@example.com", "123456789012", "FullName")]
    [TestCase("Ana", "", "123456789012", "Email")]
    [TestCase("Ana", "ana.example.com", "123456789012", "Email")]
    [TestCase("Ana", "ana@example.com", "", "Password")]
    [TestCase("Ana", "ana@example.com", "12345678901", "Password")]
    public void Given_OneInvalidField_When_Validated_Then_ReturnsOneErrorForThatField(
        string fullName, string email, string password, string expectedField)
    {
        var command = new RegisterUserCommand(fullName, email, password);

        var result = _validator.Validate(command);

        Assert.That(result.Errors.Select(x => x.PropertyName), Is.EqualTo(new[] { expectedField }));
    }
}
