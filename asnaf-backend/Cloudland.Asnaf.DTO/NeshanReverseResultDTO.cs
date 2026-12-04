namespace Cloudland.Asnaf.DTO;

public sealed class NeshanReverseResultDTO
{
    public string? FormattedAddress { get; set; }
    public string? Neighbourhood { get; set; }
    public string? MunicipalityZone { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Place { get; set; }
    public string? RouteName { get; set; }
    public string? RouteType { get; set; }
    public string? Status { get; set; }
    public bool? InTrafficZone { get; set; }
    public bool? InOddEvenZone { get; set; }
    public Guid? MatchedConstantNeighborhoodId { get; set; }
}
