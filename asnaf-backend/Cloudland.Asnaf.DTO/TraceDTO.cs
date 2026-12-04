namespace Cloudland.Asnaf.DTO;

public sealed class TraceDTO
{
    public Guid Id { get; set; }
    public Guid MissionId { get; set; }
    public string MissionStatus { get; set; } = string.Empty;
    public Guid? MissionStatusConstantId { get; set; }
    public string? MissionStatusTitle { get; set; }
    public DateTime CreateAt { get; set; }
    public Guid UserCreatedId { get; set; }
    public string? UserCreatedName { get; set; }
    public string? Desc { get; set; }
}
