namespace Cloudland.Asnaf.Microservice.Extensions;

public sealed class FusionAuthOptions
{
    public const string SectionName = "FusionAuth";

    public string APIKEY { get; set; } = string.Empty;
    public string AuthURL { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
    public string AsnafApplicationId { get; set; } = string.Empty;
}

