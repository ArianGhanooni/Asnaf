using Cloudland.Asnaf.DTO;

namespace Cloudland.Asnaf.Microservice.Services;

public interface IFuzzyRiskConfigProvider
{
    Task<FuzzyRiskSettingsDTO> GetSettingsAsync(CancellationToken ct = default);
}
