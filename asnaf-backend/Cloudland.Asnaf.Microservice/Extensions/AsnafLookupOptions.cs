namespace Cloudland.Asnaf.Microservice.Extensions;

public sealed class AsnafLookupOptions
{
    public const string SectionName = "AsnafLookups";

    public string UnionCategoryRootCode { get; set; } = string.Empty;
    public string UnionUserRoleRootCode { get; set; } = string.Empty;
}

