namespace ProcentosStickersBot.UseCases.Infrastructure;

using System.Runtime.CompilerServices;

public static class NullableExtensions
{
    public static T FailIfNull<T>(
        this T? value,
        [CallerArgumentExpression(nameof(value))] string? message = "")
        where T : class
    {
        if (value == null)
        {
            throw new ArgumentNullException(
                paramName: nameof(value),
                message: $"Value may not be null: {message}");
        }

        return value;
    }
}
