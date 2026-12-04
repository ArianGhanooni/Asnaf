using System;
using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class CreateUnifiedUserDTO
{
    public string FullName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "room"; // admin, room, union, inspector, bossRoom, roomInspector
    public string? RoleTitle { get; set; }
    public Guid? UnionId { get; set; }
    public List<Guid>? UnionIds { get; set; }
    public bool IsAllUnions { get; set; }
}

