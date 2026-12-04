namespace Cloudland.Asnaf.DTO;

public sealed class FuzzyRiskInputDTO
{
    public bool NoLicense { get; set; }
    public bool HasNonCooperation { get; set; }
    public bool HasNoSignboard { get; set; }
    public bool IsWarningExpired { get; set; }
    public double? WarningExpiryDegree { get; set; }
}
