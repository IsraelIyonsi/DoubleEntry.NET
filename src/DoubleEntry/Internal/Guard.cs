using System.Runtime.CompilerServices;

namespace DoubleEntry.Internal;

internal static class Guard
{
    public static string RequireText(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        return value;
    }

    public static string RequireId(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        if (value.Length > Constants.MaxIdLength)
        {
            throw new ArgumentException($"Id must be at most {Constants.MaxIdLength} characters.", name);
        }

        foreach (var c in value)
        {
            if (char.IsControl(c))
            {
                throw new ArgumentException("Id must not contain control characters.", name);
            }
        }

        return value;
    }

    public static T RequireDefined<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "Undefined enum value.");
        }

        return value;
    }

    public static bool Matches(NormalBalance normal, EntryDirection direction) =>
        (normal == NormalBalance.Debit) == (direction == EntryDirection.Debit);
}
