namespace Cloudland.Asnaf.DTO;

public sealed class RegionalNeighborhoodAssignmentDTO
{
    public Guid NeighborhoodConstantId { get; set; }
    public string? NeighborhoodName { get; set; }
    public string? NeighborhoodTitle { get; set; }
    public Guid? AssignedInspectorId { get; set; }
    public string? AssignedInspectorName { get; set; }
    public int TotalMissions { get; set; }
    public int CompletedMissions { get; set; }
    public int ActiveMissionsCount { get; set; }
    public DateTime? LastAssignedAt { get; set; }
    public string? AssignedDatePersian { get; set; }
}
