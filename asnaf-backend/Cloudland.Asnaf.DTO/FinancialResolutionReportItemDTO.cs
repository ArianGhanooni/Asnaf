namespace Cloudland.Asnaf.DTO;

public sealed class FinancialResolutionReportItemDTO
{
    public Guid MissionId { get; set; }
    public Guid? ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string OperatorFullName { get; set; } = string.Empty;
    public string OperatorNationalCode { get; set; } = string.Empty;
    public string UnionName { get; set; } = string.Empty;
    public string NeighborhoodName { get; set; } = string.Empty;
    public string DistrictName { get; set; } = string.Empty;
    public string ResolutionType { get; set; } = string.Empty;
    public string ResolutionTitle { get; set; } = string.Empty;
    public string PaymentCode { get; set; } = string.Empty;
    public string LetterNo { get; set; } = string.Empty;
    public string GraceEndDate { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string ResolvedByUserName { get; set; } = string.Empty;
    public string ResolvedAtPersian { get; set; } = string.Empty;
    public DateTime ResolvedAtUtc { get; set; }
}
