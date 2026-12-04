namespace Cloudland.Asnaf.Microservice.Extensions;

public sealed class NeshanOptions
{
    public const string SectionName = "Neshan";

    public string ServiceKey { get; set; } = string.Empty;
    public string MapKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.neshan.org";
}
