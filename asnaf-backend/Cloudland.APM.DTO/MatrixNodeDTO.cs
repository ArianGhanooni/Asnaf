using System;
using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class MatrixNodeDTO
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string Type { get; set; } = "menu"; // "menu" or "constant"
    public int Priority { get; set; }
    public MatrixRolePermissionsDTO Permissions { get; set; } = new();
    public List<MatrixNodeDTO> Children { get; set; } = [];
}

