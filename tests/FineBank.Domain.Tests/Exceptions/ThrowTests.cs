using FineBank.Domain.Exceptions;

namespace FineBank.Domain.Tests.Exceptions;

[TestFixture]
[TestOf(typeof(Throw))]
public class ThrowTests
{
    [Test]
    public void Given_TrueCondition_When_OnIsCalled_Then_ThrowsTheGivenException()
    {
        var exception = new InvalidCredentialsException();

        void Act() => Throw.On(() => true, () => exception);

        Assert.That(Assert.Throws<InvalidCredentialsException>(Act), Is.SameAs(exception));
    }

    [Test]
    public void Given_FalseCondition_When_OnIsCalled_Then_DoesNotCreateTheException()
    {
        var isCreated = false;

        Throw.On(() => false, () =>
        {
            isCreated = true;
            return new InvalidCredentialsException();
        });

        Assert.That(isCreated, Is.False);
    }

    [Test]
    public void Given_Null_When_OnNullIsCalled_Then_Throws()
    {
        string? text = null;
        Guid? id = null;

        void ActOnText() => Throw.OnNull(text, () => new InvalidCredentialsException());
        void ActOnId() => Throw.OnNull(id, () => new InvalidCredentialsException());

        Assert.Throws<InvalidCredentialsException>(ActOnText);
        Assert.Throws<InvalidCredentialsException>(ActOnId);
    }

    [Test]
    public void Given_Value_When_OnNullIsCalled_Then_ReturnsTheValue()
    {
        Guid? id = Guid.NewGuid();

        var result = Throw.OnNull(id, () => new InvalidCredentialsException());

        Assert.That(result, Is.EqualTo(id));
    }
}
