using System;
using System.Collections.Generic;

namespace Cloudland.APM.DTO;

public class UnifiedUserDTO
{
    public Guid Id { get; set; }
    public Guid FusionUserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // admin, room, union, inspector
    public string RoleTitle { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // chamber, union, inspector
    public string Org { get; set; } = string.Empty;
    public Guid? UnionId { get; set; }
    public List<Guid>? UnionIds { get; set; }
    public bool IsAllUnions { get; set; }
    public bool IsActive { get; set; }
    public string PermissionsSummary { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}
