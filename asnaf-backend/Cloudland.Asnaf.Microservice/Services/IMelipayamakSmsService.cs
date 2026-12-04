namespace Cloudland.Asnaf.Microservice.Services;

public sealed class SmsSendResult
{
    public bool Success { get; init; }
    public string? Value { get; init; }
    public int RetStatus { get; init; }
    public string? StrRetStatus { get; init; }
    public string Message { get; init; } = string.Empty;
}

public interface IMelipayamakSmsService
{
    Task<SmsSendResult> SendSmsAsync(string to, string text, CancellationToken ct = default);
    Task<SmsSendResult> SendByPatternAsync(string to, int bodyId, IEnumerable<string> parameters, CancellationToken ct = default);
    Task<SmsSendResult> SendFieldInspectionNotificationAsync(
        string to,
        string operatorFullName,
        string businessUnitName,
        string inspectionReason,
        string inspectionDatePersian,
        CancellationToken ct = default);
    Task<SmsSendResult> GetCreditAsync(CancellationToken ct = default);
    Task<SmsSendResult> GetDeliveryStatusAsync(long recId, CancellationToken ct = default);
}
