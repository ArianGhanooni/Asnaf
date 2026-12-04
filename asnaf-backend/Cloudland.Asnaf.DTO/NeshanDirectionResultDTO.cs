namespace Cloudland.Asnaf.DTO;

public sealed class NeshanDirectionResultDTO
{
    public string Status { get; set; } = "OK";
    public List<NeshanDirectionRouteDTO> Routes { get; set; } = [];
}

public sealed class NeshanDirectionRouteDTO
{
    public string Summary { get; set; } = string.Empty;
    public double DistanceMeters { get; set; }
    public string DistanceText { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public string DurationText { get; set; } = string.Empty;
    public string EncodedPolyline { get; set; } = string.Empty;
    public List<double[]> Coordinates { get; set; } = [];
    public List<NeshanDirectionStepDTO> Steps { get; set; } = [];
}

public sealed class NeshanDirectionStepDTO
{
    public string Name { get; set; } = string.Empty;
    public string Instruction { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Modifier { get; set; }
    public int? BearingAfter { get; set; }
    public double DistanceMeters { get; set; }
    public string DistanceText { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public string DurationText { get; set; } = string.Empty;
    public string EncodedPolyline { get; set; } = string.Empty;
    public double StartLatitude { get; set; }
    public double StartLongitude { get; set; }
}
