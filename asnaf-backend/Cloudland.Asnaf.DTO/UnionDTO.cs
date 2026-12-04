using Cloudland.APM.DTO;

namespace Cloudland.Asnaf.DTO;

public sealed class UnionDTO : BaseDTO<Guid>
{
    public string OfficialName { get; set; } = string.Empty;
    public Guid? UnionCategoryConstantId { get; set; }
    public string CategoryTitle { get; set; } = string.Empty;
    public string CategoryCode { get; set; } = string.Empty;
    public string? PresidentName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public int ActiveMembersCount { get; set; }
    public int ActiveWarningsCount { get; set; }
    public int SealedCount { get; set; }
    public int UsersCount { get; set; }
}

