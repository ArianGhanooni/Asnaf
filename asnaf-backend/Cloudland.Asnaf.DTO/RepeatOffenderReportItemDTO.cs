namespace Cloudland.Asnaf.DTO;

public sealed class RepeatOffenderReportItemDTO
{
    public string IdentifierKey { get; set; } = string.Empty;
    public string ShopName { get; set; } = string.Empty;
    public string OperatorFullName { get; set; } = string.Empty;
    public string OperatorNationalCode { get; set; } = string.Empty;
    public string OperatorPhoneNumber { get; set; } = string.Empty;
    public string UnionName { get; set; } = string.Empty;
    public string NeighborhoodName { get; set; } = string.Empty;
    public int TotalCasesCount { get; set; }
    public int WarningsCount { get; set; }
    public int SealedCount { get; set; }
    public int DismissedOrUnsealedCount { get; set; }
    public string LatestStatus { get; set; } = string.Empty;
    public string LastIncidentDatePersian { get; set; } = string.Empty;
}
