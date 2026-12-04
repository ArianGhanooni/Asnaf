namespace Cloudland.Asnaf.DTO;

public sealed class UpdateFollowupAssignmentDTO
{
    public Guid InspectorBaseProfileId { get; set; }

    /// <summary>
    /// Action type: "warning_72h" for 72-hour Article 27 warning notice,
    /// or "seal_execution" for police seal execution order.
    /// </summary>
    public string ActionType { get; set; } = string.Empty;

    public Guid? PriorityConstantId { get; set; }

    public string? OrderNo { get; set; }

    public string? Notes { get; set; }
}

