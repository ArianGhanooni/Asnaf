using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.QueryDsl;
using EntityFrameworkCore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class MissionSearchDocument
{
    public string Id { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Desc { get; set; }
    public string? InspectorFullName { get; set; }
    public string? UnionName { get; set; }
    public string? NeighborhoodName { get; set; }
    public string? MunicipalDistrictName { get; set; }
    public string? LatestStatus { get; set; }
    public string? ShopNames { get; set; }
    public string? OperatorNames { get; set; }
    public string? OperatorNationalCodes { get; set; }
    public string? OperatorPhones { get; set; }
    public string? ShopAddresses { get; set; }
    public string? SimbaTrackingCodes { get; set; }
    public string? TraceNotes { get; set; }
    public string? MissionDatePersian { get; set; }
    public DateTime CreateAt { get; set; }
    public DateTime LastModifiedAt { get; set; }
}

public sealed class AuditTraceSearchDocument
{
    public string Id { get; set; } = string.Empty;
    public string MissionId { get; set; } = string.Empty;
    public string? ShopName { get; set; }
    public string? UnionName { get; set; }
    public string? InspectorName { get; set; }
    public string? MissionStatus { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
}

public sealed class VoidedMissionSearchDocument
{
    public string Id { get; set; } = string.Empty;
    public string? ShopName { get; set; }
    public string? OperatorFullName { get; set; }
    public string? UnionName { get; set; }
    public string? InspectorName { get; set; }
    public string? Desc { get; set; }
}

public sealed class MissionSearchService(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    IRepository<Mission> missionRepository,
    IAsnafLookupService lookupService,
    ILogger<MissionSearchService> logger) : IMissionSearchService
{
    private readonly ElasticsearchClient? _elasticClient = serviceProvider.GetService<ElasticsearchClient>();
    private readonly string _indexName = configuration["elasticsearch:missionsIndex"]
        ?? configuration["elasticsearch:index"]
        ?? "asnaf-missions";
    private const string AuditTracesIndexName = "asnaf-audit-traces";
    private const string VoidedMissionsIndexName = "asnaf-voided-missions";

    private static volatile bool _initialSyncAttempted;
    private static volatile bool _auditTracesSyncAttempted;
    private static volatile bool _voidedSyncAttempted;

    public async Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchMissionIdsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null || string.IsNullOrWhiteSpace(query))
        {
            return ([], false);
        }

        var normalized = query.CleanPersianText().NormalizeDigits();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return ([], false);
        }

        try
        {
            await EnsureIndexReadyAsync(cancellationToken);

            var wildcardTerm = $"*{EscapeWildcard(normalized)}*";

            var response = await _elasticClient.SearchAsync<MissionSearchDocument>(s => s
                .Indices(_indexName)
                .Size(2000)
                .Query(q => q.Bool(b => b
                    .Should(
                        sh => sh.MultiMatch(mm => mm
                            .Query(normalized)
                            .Fields(new[]
                            {
                                "title^3",
                                "shopNames^3",
                                "operatorNames^3",
                                "operatorNationalCodes^4",
                                "operatorPhones^4",
                                "simbaTrackingCodes^4",
                                "inspectorFullName^2",
                                "unionName^2",
                                "neighborhoodName^2",
                                "municipalDistrictName^2",
                                "shopAddresses^2",
                                "desc",
                                "traceNotes",
                                "missionDatePersian"
                            })
                            .Type(TextQueryType.BestFields)
                            .Fuzziness(new Fuzziness("AUTO"))),
                        sh => sh.QueryString(qs => qs
                            .Query(wildcardTerm)
                            .DefaultOperator(Operator.And)
                            .AnalyzeWildcard(true)
                            .Fields(new[]
                            {
                                "title",
                                "shopNames",
                                "operatorNames",
                                "operatorNationalCodes",
                                "operatorPhones",
                                "simbaTrackingCodes",
                                "inspectorFullName",
                                "unionName",
                                "neighborhoodName",
                                "municipalDistrictName",
                                "shopAddresses",
                                "desc",
                                "traceNotes",
                                "id"
                            })))
                    .MinimumShouldMatch(1))),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                logger.LogWarning("Elasticsearch mission search failed: {Debug}", response.DebugInformation);
                return ([], false);
            }

            var ids = new List<Guid>();
            foreach (var doc in response.Documents)
            {
                if (Guid.TryParse(doc.Id, out var id))
                {
                    ids.Add(id);
                }
            }

            return (ids, true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Elasticsearch search error; falling back to SQL search.");
            return ([], false);
        }
    }

    public async Task IndexMissionByIdAsync(Guid missionId, CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null || missionId == Guid.Empty)
        {
            return;
        }

        try
        {
            var query = missionRepository.SingleResultQuery()
                .AndFilter(m => !m.hidden && m.Id == missionId)
                .Include(q => q.Include(m => m.BaseProfile))
                .Include(q => q.Include(m => m.Shops))
                .Include(q => q.Include(m => m.AllowedNeighborhoods))
                .Include(q => q.Include(m => m.Union))
                .Include(q => q.Include(m => m.Traces));

            var mission = await missionRepository.SingleOrDefaultAsync(query, cancellationToken);
            if (mission == null)
            {
                await DeleteMissionAsync(missionId, cancellationToken);
                return;
            }

            var enriched = await lookupService.EnrichMissionsAsync([mission], cancellationToken);
            var dto = enriched.FirstOrDefault();
            if (dto == null)
            {
                return;
            }

            await EnsureIndexExistsAsync(cancellationToken);
            var doc = MapToDocument(dto);
            var res = await _elasticClient.IndexAsync(doc, i => i.Index(_indexName).Id(doc.Id), cancellationToken);
            if (!res.IsValidResponse)
            {
                logger.LogWarning("Failed to index mission {MissionId} in Elasticsearch: {Debug}", missionId, res.DebugInformation);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error indexing mission {MissionId} in Elasticsearch.", missionId);
        }
    }

    public async Task DeleteMissionAsync(Guid missionId, CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null || missionId == Guid.Empty)
        {
            return;
        }

        try
        {
            await _elasticClient.DeleteAsync<MissionSearchDocument>(
                missionId.ToString(),
                d => d.Index(_indexName),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error deleting mission {MissionId} from Elasticsearch.", missionId);
        }
    }

    public async Task<int> ReindexAllMissionsAsync(CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null)
        {
            return 0;
        }

        await EnsureIndexExistsAsync(cancellationToken);

        var query = missionRepository.MultipleResultQuery()
            .AndFilter(m => !m.hidden)
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.Traces));

        var missions = (await missionRepository.SearchAsync(query, cancellationToken)).ToList();
        if (missions.Count == 0)
        {
            return 0;
        }

        var enriched = await lookupService.EnrichMissionsAsync(missions, cancellationToken);
        var docs = enriched.Select(MapToDocument).ToList();

        const int batchSize = 500;
        var indexed = 0;
        for (var i = 0; i < docs.Count; i += batchSize)
        {
            var batch = docs.Skip(i).Take(batchSize).ToList();
            var bulkResponse = await _elasticClient.BulkAsync(b => b
                .Index(_indexName)
                .IndexMany(batch, (op, doc) => op.Id(doc.Id)),
                cancellationToken);

            if (!bulkResponse.IsValidResponse)
            {
                logger.LogWarning("Elasticsearch bulk reindex warning: {Debug}", bulkResponse.DebugInformation);
            }
            else
            {
                indexed += batch.Count;
            }
        }

        return indexed;
    }

    private async Task EnsureIndexReadyAsync(CancellationToken cancellationToken)
    {
        if (_elasticClient == null) return;

        var exists = await _elasticClient.Indices.ExistsAsync(_indexName, cancellationToken);
        if (!exists.Exists)
        {
            await EnsureIndexExistsAsync(cancellationToken);
            if (!_initialSyncAttempted)
            {
                _initialSyncAttempted = true;
                await ReindexAllMissionsAsync(cancellationToken);
            }
            return;
        }

        if (!_initialSyncAttempted)
        {
            _initialSyncAttempted = true;
            var countResp = await _elasticClient.CountAsync<MissionSearchDocument>(c => c.Indices(_indexName), cancellationToken);
            if (countResp.IsValidResponse && countResp.Count == 0)
            {
                await ReindexAllMissionsAsync(cancellationToken);
            }
        }
    }

    private async Task EnsureIndexExistsAsync(CancellationToken cancellationToken)
    {
        if (_elasticClient == null) return;

        var exists = await _elasticClient.Indices.ExistsAsync(_indexName, cancellationToken);
        if (!exists.Exists)
        {
            await _elasticClient.Indices.CreateAsync(_indexName, cancellationToken);
        }
    }

    private static MissionSearchDocument MapToDocument(MissionDTO dto)
    {
        var shops = dto.Shops ?? [];
        var traces = dto.Traces ?? [];

        var shopNames = shops.Select(s => s.BusinessUnitName).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (!string.IsNullOrWhiteSpace(dto.ShopName)) shopNames.Add(dto.ShopName);

        var operatorNames = shops
            .Select(s => $"{s.OperatorFirstName} {s.OperatorLastName}".Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
        if (!string.IsNullOrWhiteSpace(dto.OperatorFullName)) operatorNames.Add(dto.OperatorFullName);

        var nationalCodes = shops.Select(s => s.OperatorNationalCode).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (!string.IsNullOrWhiteSpace(dto.OperatorNationalCode)) nationalCodes.Add(dto.OperatorNationalCode);

        var phones = shops.Select(s => s.OperatorPhoneNumber).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (!string.IsNullOrWhiteSpace(dto.OperatorPhoneNumber)) phones.Add(dto.OperatorPhoneNumber);

        var addresses = shops.Select(s => s.BusinessUnitAddress).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (!string.IsNullOrWhiteSpace(dto.BusinessUnitAddress)) addresses.Add(dto.BusinessUnitAddress);

        var simbaCodes = new List<string>();
        if (!string.IsNullOrWhiteSpace(dto.SimbaTrackingCode)) simbaCodes.Add(dto.SimbaTrackingCode);

        var traceNotes = traces.Select(t => t.Desc).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();

        return new MissionSearchDocument
        {
            Id = dto.Id.ToString(),
            Title = dto.Title,
            Desc = dto.Desc,
            InspectorFullName = dto.InspectorFullName,
            UnionName = dto.UnionName,
            NeighborhoodName = dto.NeighborhoodName,
            MunicipalDistrictName = dto.MunicipalDistrictName,
            LatestStatus = dto.LatestStatus,
            ShopNames = string.Join(" | ", shopNames.Distinct()),
            OperatorNames = string.Join(" | ", operatorNames.Distinct()),
            OperatorNationalCodes = string.Join(" | ", nationalCodes.Distinct()),
            OperatorPhones = string.Join(" | ", phones.Distinct()),
            ShopAddresses = string.Join(" | ", addresses.Distinct()),
            SimbaTrackingCodes = string.Join(" | ", simbaCodes.Distinct()),
            TraceNotes = string.Join(" | ", traceNotes.Distinct()),
            MissionDatePersian = dto.MissionDatePersian,
            CreateAt = dto.CreateAt,
            LastModifiedAt = dto.LastModifiedAt
        };
    }

    public async Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchAuditTraceIdsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null || string.IsNullOrWhiteSpace(query))
        {
            return ([], false);
        }

        var normalized = query.CleanPersianText().NormalizeDigits();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return ([], false);
        }

        try
        {
            await EnsureAuditTracesIndexReadyAsync(cancellationToken);

            var wildcardTerm = $"*{EscapeWildcard(normalized)}*";
            var response = await _elasticClient.SearchAsync<AuditTraceSearchDocument>(s => s
                .Indices(AuditTracesIndexName)
                .Size(5000)
                .Query(q => q.Bool(b => b
                    .Should(
                        sh => sh.MultiMatch(mm => mm
                            .Query(normalized)
                            .Fields(new[]
                            {
                                "shopName^3",
                                "unionName^2",
                                "inspectorName^2",
                                "missionStatus^2",
                                "title^2",
                                "description"
                            })
                            .Type(TextQueryType.BestFields)
                            .Fuzziness(new Fuzziness("AUTO"))),
                        sh => sh.QueryString(qs => qs
                            .Query(wildcardTerm)
                            .DefaultOperator(Operator.And)
                            .AnalyzeWildcard(true)
                            .Fields(new[]
                            {
                                "shopName",
                                "unionName",
                                "inspectorName",
                                "missionStatus",
                                "title",
                                "description"
                            })))
                    .MinimumShouldMatch(1))),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                return ([], false);
            }

            var ids = new List<Guid>();
            foreach (var doc in response.Documents)
            {
                if (Guid.TryParse(doc.Id, out var id))
                {
                    ids.Add(id);
                }
            }
            return (ids, true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Elasticsearch audit traces search error; falling back to SQL.");
            return ([], false);
        }
    }

    public async Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchVoidedMissionIdsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (_elasticClient == null || string.IsNullOrWhiteSpace(query))
        {
            return ([], false);
        }

        var normalized = query.CleanPersianText().NormalizeDigits();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return ([], false);
        }

        try
        {
            await EnsureVoidedMissionsIndexReadyAsync(cancellationToken);

            var wildcardTerm = $"*{EscapeWildcard(normalized)}*";
            var response = await _elasticClient.SearchAsync<VoidedMissionSearchDocument>(s => s
                .Indices(VoidedMissionsIndexName)
                .Size(2000)
                .Query(q => q.Bool(b => b
                    .Should(
                        sh => sh.MultiMatch(mm => mm
                            .Query(normalized)
                            .Fields(new[]
                            {
                                "shopName^3",
                                "operatorFullName^3",
                                "unionName^2",
                                "inspectorName^2",
                                "desc"
                            })
                            .Type(TextQueryType.BestFields)
                            .Fuzziness(new Fuzziness("AUTO"))),
                        sh => sh.QueryString(qs => qs
                            .Query(wildcardTerm)
                            .DefaultOperator(Operator.And)
                            .AnalyzeWildcard(true)
                            .Fields(new[]
                            {
                                "shopName",
                                "operatorFullName",
                                "unionName",
                                "inspectorName",
                                "desc"
                            })))
                    .MinimumShouldMatch(1))),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                return ([], false);
            }

            var ids = new List<Guid>();
            foreach (var doc in response.Documents)
            {
                if (Guid.TryParse(doc.Id, out var id))
                {
                    ids.Add(id);
                }
            }
            return (ids, true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Elasticsearch voided missions search error; falling back to SQL.");
            return ([], false);
        }
    }

    private async Task EnsureAuditTracesIndexReadyAsync(CancellationToken cancellationToken)
    {
        if (_elasticClient == null) return;

        var exists = await _elasticClient.Indices.ExistsAsync(AuditTracesIndexName, cancellationToken);
        if (!exists.Exists)
        {
            await _elasticClient.Indices.CreateAsync(AuditTracesIndexName, cancellationToken);
        }
        else if (_auditTracesSyncAttempted)
        {
            return;
        }

        if (_auditTracesSyncAttempted) return;
        _auditTracesSyncAttempted = true;

        var countResp = await _elasticClient.CountAsync<AuditTraceSearchDocument>(c => c.Indices(AuditTracesIndexName), cancellationToken);
        if (countResp.IsValidResponse && countResp.Count > 0)
        {
            return;
        }

        var query = missionRepository.MultipleResultQuery()
            .AndFilter(m => !m.hidden)
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.Traces));

        var missions = (await missionRepository.SearchAsync(query, cancellationToken)).ToList();
        var docs = new List<AuditTraceSearchDocument>();

        foreach (var m in missions)
        {
            var shopName = m.Shops.FirstOrDefault(s => !s.hidden)?.BusinessUnitName ?? m.title ?? "ماموریت میدانی";
            var unionName = m.Union?.OfficialName ?? m.Union?.title ?? "";
            var inspectorName = m.BaseProfile != null
                ? $"{m.BaseProfile.FirstName} {m.BaseProfile.LastName}".Trim()
                : "";

            foreach (var t in m.Traces.Where(x => !x.hidden))
            {
                docs.Add(new AuditTraceSearchDocument
                {
                    Id = t.Id.ToString(),
                    MissionId = m.Id.ToString(),
                    ShopName = shopName,
                    UnionName = unionName,
                    InspectorName = inspectorName,
                    MissionStatus = t.MissionStatus,
                    Title = t.title,
                    Description = t.desc
                });
            }
        }

        const int batchSize = 500;
        for (var i = 0; i < docs.Count; i += batchSize)
        {
            var batch = docs.Skip(i).Take(batchSize).ToList();
            await _elasticClient.BulkAsync(b => b
                .Index(AuditTracesIndexName)
                .IndexMany(batch, (op, doc) => op.Id(doc.Id)),
                cancellationToken);
        }
    }

    private async Task EnsureVoidedMissionsIndexReadyAsync(CancellationToken cancellationToken)
    {
        if (_elasticClient == null) return;

        var exists = await _elasticClient.Indices.ExistsAsync(VoidedMissionsIndexName, cancellationToken);
        if (!exists.Exists)
        {
            await _elasticClient.Indices.CreateAsync(VoidedMissionsIndexName, cancellationToken);
        }
        else if (_voidedSyncAttempted)
        {
            return;
        }

        if (_voidedSyncAttempted) return;
        _voidedSyncAttempted = true;

        var countResp = await _elasticClient.CountAsync<VoidedMissionSearchDocument>(c => c.Indices(VoidedMissionsIndexName), cancellationToken);
        if (countResp.IsValidResponse && countResp.Count > 0)
        {
            return;
        }

        var query = missionRepository.MultipleResultQuery()
            .AndFilter(m => m.hidden && m.desc != null && m.desc.Contains("ابطال"))
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.Union));

        var voided = (await missionRepository.SearchAsync(query, cancellationToken)).ToList();
        if (voided.Count == 0) return;

        var docs = voided.Select(m =>
        {
            var shop = m.Shops.FirstOrDefault();
            return new VoidedMissionSearchDocument
            {
                Id = m.Id.ToString(),
                ShopName = shop?.BusinessUnitName ?? m.title ?? "ماموریت میدانی",
                OperatorFullName = shop != null ? $"{shop.OperatorFirstName} {shop.OperatorLastName}".Trim() : "",
                UnionName = m.Union?.OfficialName ?? m.Union?.title ?? "",
                InspectorName = m.BaseProfile != null ? $"{m.BaseProfile.FirstName} {m.BaseProfile.LastName}".Trim() : "",
                Desc = m.desc
            };
        }).ToList();

        await _elasticClient.BulkAsync(b => b
            .Index(VoidedMissionsIndexName)
            .IndexMany(docs, (op, doc) => op.Id(doc.Id)),
            cancellationToken);
    }

    private static string EscapeWildcard(string input)
    {
        return input
            .Replace("\\", "\\\\")
            .Replace("+", "\\+")
            .Replace("-", "\\-")
            .Replace("=", "\\=")
            .Replace("&&", "\\&&")
            .Replace("||", "\\||")
            .Replace(">", "\\>")
            .Replace("<", "\\<")
            .Replace("!", "\\!")
            .Replace("(", "\\(")
            .Replace(")", "\\)")
            .Replace("{", "\\{")
            .Replace("}", "\\}")
            .Replace("[", "\\[")
            .Replace("]", "\\]")
            .Replace("^", "\\^")
            .Replace("\"", "\\\"")
            .Replace("~", "\\~")
            .Replace(":", "\\:")
            .Replace("/", "\\/");
    }
}
