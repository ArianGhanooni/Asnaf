using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class SystemMenuItemDefinition
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? ParentCode { get; set; }
    public int Priority { get; set; }
    public List<SystemMenuItemDefinition>? Children { get; set; }
}

