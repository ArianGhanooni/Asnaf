namespace Cloudland.Asnaf.DTO;

public sealed class AssignFollowupBatchDTO
{
    public Guid InspectorBaseProfileId { get; set; }

    /// <summary>
    /// Action type: "warning_72h" for 72-hour Article 27 warning notice,
    /// or "seal_execution" for police seal execution order.
    /// </summary>
    public string ActionType { get; set; } = string.Empty;

    public List<Guid> ShopIds { get; set; } = [];

    public Guid? PriorityConstantId { get; set; }

    public string? MissionDatePersian { get; set; }

    public string? MissionEndDatePersian { get; set; }

    public string? MissionTime { get; set; }

    public string? OrderNo { get; set; }

    public string? Notes { get; set; }
}

