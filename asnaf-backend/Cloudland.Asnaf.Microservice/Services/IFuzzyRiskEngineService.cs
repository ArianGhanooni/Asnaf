using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;

namespace Cloudland.Asnaf.Microservice.Services;

public interface IFuzzyRiskEngineService
{
    Task<FuzzyRiskSettingsDTO> GetSettingsAsync(CancellationToken ct = default);

    FuzzyRiskEvaluationDTO Evaluate(FuzzyRiskInputDTO input, FuzzyRiskSettingsDTO settings);

    FuzzyRiskEvaluationDTO EvaluateShop(
        Shop shop,
        FuzzyRiskSettingsDTO settings,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null);

    FuzzyRiskEvaluationDTO ApplyEvaluationToShop(
        Shop shop,
        FuzzyRiskSettingsDTO settings,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null);

    Task<FuzzyRiskEvaluationDTO> EvaluateAsync(FuzzyRiskInputDTO input, CancellationToken ct = default);

    Task<FuzzyRiskEvaluationDTO> EvaluateShopAsync(
        Shop shop,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null,
        CancellationToken ct = default);

    Task<FuzzyRiskEvaluationDTO> ApplyEvaluationToShopAsync(
        Shop shop,
        IEnumerable<Trace>? traces = null,
        DateTime? nowUtc = null,
        CancellationToken ct = default);
}
