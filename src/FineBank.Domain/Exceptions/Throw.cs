namespace FineBank.Domain.Exceptions;

public static class Throw
{
    public static void On(Func<bool> condition, Func<Exception> createException)
    {
        if (condition())
            throw createException();
    }

    public static T OnNull<T>(T? value, Func<Exception> createException) where T : class =>
        value ?? throw createException();

    public static T OnNull<T>(T? value, Func<Exception> createException) where T : struct =>
        value ?? throw createException();
}
