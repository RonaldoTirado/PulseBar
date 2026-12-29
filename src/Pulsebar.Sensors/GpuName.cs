namespace Pulsebar.Sensors;

internal static class GpuName
{
    private static readonly string[] Trademarks = ["(R)", "(TM)"];
    private static readonly string[] RedundantWords = ["NVIDIA", "GeForce", "AMD", "Radeon", "Intel", "Graphics"];

    public static string Shorten(string fullName)
    {
        var words = Trademarks
            .Aggregate(fullName, (name, mark) => name.Replace(mark, " ", StringComparison.OrdinalIgnoreCase))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var distinctive = words
            .Where(word => !RedundantWords.Contains(word, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        return string.Join(' ', distinctive.Length > 0 ? distinctive : words);
    }
}
