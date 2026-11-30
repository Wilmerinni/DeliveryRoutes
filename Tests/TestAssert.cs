namespace Tests;

internal static class TestAssert
{
    // Public members
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    public static void True(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void SequenceEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual)
    {
        True(expected.SequenceEqual(actual),
            $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }

    public static void Throws<T>(Action action, params string[] messageParts) where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            foreach (var part in messageParts)
            {
                True(error.Message.Contains(part, StringComparison.Ordinal),
                    $"Expected «{part}» in the error message. Got «{error.Message}».");
            }
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
