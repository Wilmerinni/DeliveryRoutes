namespace Tests;

internal static class TestData
{
    // Public Methods
    public static string PathFor(string name) => Path.Combine(AppContext.BaseDirectory, "Data", name);

    public static void WithFile(string content, Action<string> test)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, content);
            test(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
