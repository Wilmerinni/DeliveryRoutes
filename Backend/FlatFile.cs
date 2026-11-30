namespace Backend;

internal static class FlatFile
{
    // Public members
    public static IEnumerable<(int Line, string[] Fields)> ReadRows(string path, int fieldCount)
    {
        var lineNumber = 0;
        foreach (var rawLine in File.ReadLines(path))
        {
            lineNumber++;
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var fields = line.Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length != fieldCount || fields.Any(string.IsNullOrEmpty))
            {
                throw Error(path, lineNumber, $"Se esperaban {fieldCount} campos no vacíos separados por comas.");
            }

            yield return (lineNumber, fields);
        }
    }

    public static FormatException Error(string path, int line, string message)
    {
        return new FormatException($"Archivo «{path}», línea {line}. {message}");
    }
}
