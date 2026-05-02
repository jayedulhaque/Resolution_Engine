namespace DotNetClient.Models;

public sealed class AnalyzePoeResponse
{
    public double Score { get; set; }

    public string Decision { get; set; } = string.Empty;

    public List<LabelResult> Labels { get; set; } = [];
}

public sealed class LabelResult
{
    public string Description { get; set; } = string.Empty;

    public double Score { get; set; }
}
