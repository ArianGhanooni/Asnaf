namespace Cloudland.Asnaf.DTO;

public sealed class ResolveMissionDTO
{
    /// <summary>
    /// Resolution type: "dismissal" for Article 27 reconciliation / dismissal,
    /// or "unseal" for unsealing business unit.
    /// </summary>
    public string ResolutionType { get; set; } = string.Empty;

    /// <summary>
    /// Fine payment tracking code stored in tblTransaction.
    /// </summary>
    public string PaymentCode { get; set; } = string.Empty;

    public string? ResolutionLetterNo { get; set; }

    public string? GraceEndDate { get; set; }

    public string? Notes { get; set; }
}

