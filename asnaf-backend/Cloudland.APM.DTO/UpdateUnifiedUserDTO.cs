using System;
using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class UpdateUnifiedUserDTO
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
    public string? NationalId { get; set; }
    public string? Mobile { get; set; }
    public string? Role { get; set; } // admin, room, union, inspector, roomInspector, bossRoom
    public string? RoleTitle { get; set; }
    public Guid? UnionId { get; set; }
    public List<Guid>? UnionIds { get; set; }
    public bool IsAllUnions { get; set; }
    public string? Password { get; set; } // Optional: only resets if provided
}

