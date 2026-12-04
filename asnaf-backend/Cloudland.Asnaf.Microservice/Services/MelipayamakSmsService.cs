using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using EntityFrameworkCore.Repository.Interfaces;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class MelipayamakSmsService(
    HttpClient httpClient,
    IRepository<Constant> constantRepository,
    ILogger<MelipayamakSmsService> logger) : IMelipayamakSmsService
{
    private const string SmsSettingsRootCode = "SMS_SETTINGS";
    private const string DefaultBaseUrl = "https://rest.payamak-panel.com/api/SendSMS";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed record SmsConfig(
        bool Enabled,
        string BaseUrl,
        string Username,
        string Password,
        string From,
        bool IsFlash,
        bool UsePattern,
        int? FieldInspectionBodyId,
        string FieldInspectionTemplate,
        string DefaultTestText);

    private sealed class PayamakResponse
    {
        [JsonPropertyName("Value")]
        public string? Value { get; set; }

        [JsonPropertyName("RetStatus")]
        public int RetStatus { get; set; }

        [JsonPropertyName("StrRetStatus")]
        public string? StrRetStatus { get; set; }
    }

    public async Task<SmsSendResult> SendFieldInspectionNotificationAsync(
        string to,
        string operatorFullName,
        string businessUnitName,
        string inspectionReason,
        string inspectionDatePersian,
        CancellationToken ct = default)
    {
        var config = await LoadConfigAsync(ct);
        if (config == null)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "تنظیمات سامانه پیامک (SMS_SETTINGS) در جدول ثوابت یافت نشد."
            };
        }

        if (!config.Enabled)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "ارسال پیامک در ثوابت غیرفعال است (SMS_ENABLED=false)."
            };
        }

        var cleanOperator = string.IsNullOrWhiteSpace(operatorFullName) ? "متصدی محترم" : operatorFullName.Trim();
        var cleanUnit = string.IsNullOrWhiteSpace(businessUnitName) ? "واحد صنفی" : businessUnitName.Trim();
        var cleanReason = string.IsNullOrWhiteSpace(inspectionReason) ? "عدم رعایت ضوابط صنفی" : inspectionReason.Trim();
        var cleanDate = string.IsNullOrWhiteSpace(inspectionDatePersian) ? "-" : inspectionDatePersian.Trim();

        if (config.UsePattern && config.FieldInspectionBodyId is > 0)
        {
            return await SendByPatternInternalAsync(
                config,
                to,
                config.FieldInspectionBodyId.Value,
                [cleanOperator, cleanUnit, cleanReason, cleanDate],
                ct);
        }

        if (string.IsNullOrWhiteSpace(config.FieldInspectionTemplate))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "قالب پیامک ثبت سرکشی (SMS_FIELD_INSPECTION_TEMPLATE) در جدول ثوابت تعریف نشده است."
            };
        }

        var text = config.FieldInspectionTemplate
            .Replace("\\r\\n", "\n")
            .Replace("\\n", "\n")
            .Replace("{OperatorFullName}", cleanOperator)
            .Replace("{BusinessUnitName}", cleanUnit)
            .Replace("{InspectionReason}", cleanReason)
            .Replace("{InspectionDate}", cleanDate);

        return await SendSmsInternalAsync(config, to, text, ct);
    }

    public async Task<SmsSendResult> SendSmsAsync(string to, string text, CancellationToken ct = default)
    {
        var config = await LoadConfigAsync(ct);
        if (config == null)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "تنظیمات سامانه پیامک (SMS_SETTINGS) در جدول ثوابت یافت نشد."
            };
        }

        if (!config.Enabled)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "ارسال پیامک در ثوابت غیرفعال است (SMS_ENABLED=false)."
            };
        }

        var resolvedText = string.IsNullOrWhiteSpace(text) ? config.DefaultTestText : text;
        if (string.IsNullOrWhiteSpace(resolvedText))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "متن پیش‌فرض پیامک تست در تنظیمات سامانه (SMS_DEFAULT_TEST_TEXT) تعریف نشده است."
            };
        }

        return await SendSmsInternalAsync(config, to, resolvedText, ct);
    }

    public async Task<SmsSendResult> SendByPatternAsync(
        string to,
        int bodyId,
        IEnumerable<string> parameters,
        CancellationToken ct = default)
    {
        var config = await LoadConfigAsync(ct);
        if (config == null)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "تنظیمات سامانه پیامک (SMS_SETTINGS) در جدول ثوابت یافت نشد."
            };
        }

        if (!config.Enabled)
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "ارسال پیامک در ثوابت غیرفعال است (SMS_ENABLED=false)."
            };
        }

        return await SendByPatternInternalAsync(config, to, bodyId, parameters, ct);
    }

    public async Task<SmsSendResult> GetCreditAsync(CancellationToken ct = default)
    {
        var config = await LoadConfigAsync(ct);
        if (config == null || string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrWhiteSpace(config.Password))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "نام کاربری یا ApiKey سامانه پیامک در ثوابت تکمیل نشده است."
            };
        }

        var endpoint = $"{config.BaseUrl.TrimEnd('/')}/GetCredit";
        return await PostPayamakAsync(endpoint, new
        {
            username = config.Username,
            password = config.Password
        }, ct, checkSendErrorCodes: false);
    }

    public async Task<SmsSendResult> GetDeliveryStatusAsync(long recId, CancellationToken ct = default)
    {
        var config = await LoadConfigAsync(ct);
        if (config == null || string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrWhiteSpace(config.Password))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "نام کاربری یا ApiKey سامانه پیامک در ثوابت تکمیل نشده است."
            };
        }

        var endpoint = $"{config.BaseUrl.TrimEnd('/')}/GetDeliveries2";
        return await PostPayamakAsync(endpoint, new
        {
            username = config.Username,
            password = config.Password,
            recID = recId
        }, ct, checkSendErrorCodes: false);
    }

    private async Task<SmsSendResult> SendSmsInternalAsync(
        SmsConfig config,
        string to,
        string text,
        CancellationToken ct)
    {
        var normalizedTo = NormalizeMobile(to);
        if (string.IsNullOrWhiteSpace(normalizedTo))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "شماره موبایل گیرنده معتبر نیست."
            };
        }

        if (string.IsNullOrWhiteSpace(config.Username) ||
            string.IsNullOrWhiteSpace(config.Password) ||
            string.IsNullOrWhiteSpace(config.From))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "تنظیمات SMS_USERNAME، SMS_PASSWORD (ApiKey) یا SMS_FROM در ثوابت تکمیل نشده است."
            };
        }

        var endpoint = $"{config.BaseUrl.TrimEnd('/')}/SendSMS";
        var payload = new
        {
            username = config.Username,
            password = config.Password,
            to = normalizedTo,
            from = config.From,
            text,
            isFlash = config.IsFlash
        };

        return await PostPayamakAsync(endpoint, payload, ct);
    }

    private async Task<SmsSendResult> SendByPatternInternalAsync(
        SmsConfig config,
        string to,
        int bodyId,
        IEnumerable<string> parameters,
        CancellationToken ct)
    {
        var normalizedTo = NormalizeMobile(to);
        if (string.IsNullOrWhiteSpace(normalizedTo))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "شماره موبایل گیرنده معتبر نیست."
            };
        }

        if (string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrWhiteSpace(config.Password))
        {
            return new SmsSendResult
            {
                Success = false,
                Message = "نام کاربری یا ApiKey سامانه پیامک در ثوابت تکمیل نشده است."
            };
        }

        var endpoint = $"{config.BaseUrl.TrimEnd('/')}/BaseServiceNumber";
        var payload = new
        {
            username = config.Username,
            password = config.Password,
            text = string.Join(";", parameters),
            to = normalizedTo,
            bodyId
        };

        return await PostPayamakAsync(endpoint, payload, ct);
    }

    private async Task<SmsSendResult> PostPayamakAsync(string url, object payload, CancellationToken ct, bool checkSendErrorCodes = true)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(url, payload, ct);
            var rawBody = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Melipayamak HTTP error {StatusCode} on {Url}: {Body}", (int)response.StatusCode, url, rawBody);
                return new SmsSendResult
                {
                    Success = false,
                    RetStatus = (int)response.StatusCode,
                    StrRetStatus = response.StatusCode.ToString(),
                    Value = rawBody,
                    Message = $"خطای ارتباط با وب‌سرویس ملی پیامک (HTTP {(int)response.StatusCode})."
                };
            }

            var parsed = JsonSerializer.Deserialize<PayamakResponse>(rawBody, JsonOptions);
            if (parsed == null)
            {
                return new SmsSendResult
                {
                    Success = false,
                    Value = rawBody,
                    Message = "پاسخ وب‌سرویس ملی پیامک قابل پردازش نبود."
                };
            }

            var isSuccess = parsed.RetStatus == 1 &&
                            string.Equals(parsed.StrRetStatus?.Trim(), "Ok", StringComparison.OrdinalIgnoreCase) &&
                            (!checkSendErrorCodes || !IsKnownErrorValue(parsed.Value));

            var message = isSuccess
                ? $"عملیات با موفقیت انجام شد. (Value: {parsed.Value})"
                : DescribePayamakCode(parsed.Value, parsed.StrRetStatus);

            if (!isSuccess)
            {
                logger.LogWarning("Melipayamak rejected request on {Url}: RetStatus={RetStatus}, StrRetStatus={StrRetStatus}, Value={Value}",
                    url, parsed.RetStatus, parsed.StrRetStatus, parsed.Value);
            }

            return new SmsSendResult
            {
                Success = isSuccess,
                Value = parsed.Value,
                RetStatus = parsed.RetStatus,
                StrRetStatus = parsed.StrRetStatus,
                Message = message
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception while calling Melipayamak endpoint {Url}", url);
            return new SmsSendResult
            {
                Success = false,
                Message = $"خطا در ارتباط با سامانه پیامک: {ex.Message}"
            };
        }
    }

    private async Task<SmsConfig?> LoadConfigAsync(CancellationToken ct)
    {
        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ConstantValue == SmsSettingsRootCode);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct);
        if (root == null)
        {
            logger.LogWarning("Root constant '{RootCode}' not found in tblConstant.", SmsSettingsRootCode);
            return null;
        }

        var childrenQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId == root.Id && !c.hidden && !c.Disabled);
        var children = await constantRepository.SearchAsync(childrenQuery, ct);

        string? GetSetting(string key)
        {
            var match = children.FirstOrDefault(c =>
                string.Equals(c.desc?.Trim(), key, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.title?.Trim(), key, StringComparison.OrdinalIgnoreCase) ||
                (c.title != null && c.title.Contains(key, StringComparison.OrdinalIgnoreCase)));
            return match?.ConstantValue?.Trim();
        }

        var enabledRaw = GetSetting("SMS_ENABLED");
        var enabled = string.IsNullOrWhiteSpace(enabledRaw) || !string.Equals(enabledRaw, "false", StringComparison.OrdinalIgnoreCase);

        var baseUrl = GetSetting("SMS_BASE_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = DefaultBaseUrl;

        var username = GetSetting("SMS_USERNAME") ?? string.Empty;
        var password = GetSetting("SMS_PASSWORD") ?? string.Empty;
        var from = GetSetting("SMS_FROM") ?? string.Empty;

        var isFlash = string.Equals(GetSetting("SMS_IS_FLASH"), "true", StringComparison.OrdinalIgnoreCase);

        int? bodyId = int.TryParse(GetSetting("SMS_FIELD_INSPECTION_BODY_ID"), out var parsedBodyId) && parsedBodyId > 0
            ? parsedBodyId
            : null;

        var usePatternRaw = GetSetting("SMS_USE_PATTERN");
        var usePattern = string.Equals(usePatternRaw, "true", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(usePatternRaw, "1", StringComparison.OrdinalIgnoreCase) ||
                         (string.IsNullOrWhiteSpace(usePatternRaw) && bodyId is > 0);

        var template = GetSetting("SMS_FIELD_INSPECTION_TEMPLATE") ?? string.Empty;

        var defaultTestText = (GetSetting("SMS_DEFAULT_TEST_TEXT") ?? string.Empty)
            .Replace("\\r\\n", "\n")
            .Replace("\\n", "\n");

        return new SmsConfig(enabled, baseUrl, username, password, from, isFlash, usePattern, bodyId, template, defaultTestText);
    }

    private static string NormalizeMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return string.Empty;
        var normalized = mobile.NormalizeIranianPhone().Trim();
        if (normalized.StartsWith("+98"))
            normalized = "0" + normalized[3..];
        else if (normalized.StartsWith("98") && normalized.Length == 12)
            normalized = "0" + normalized[2..];
        return normalized;
    }

    private static bool IsKnownErrorValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!long.TryParse(value.Split(',')[0].Trim(), out var code)) return false;
        return code <= 19;
    }

    private static string DescribePayamakCode(string? value, string? strRetStatus) => value?.Trim() switch
    {
        "-111" => "IP درخواست‌کننده در پنل ملی پیامک نامعتبر است.",
        "-110" => "الزام استفاده از ApiKey به جای رمز عبور در تنظیمات وب‌سرویس.",
        "-109" => "الزام تنظیم IP مجاز در پنل ملی پیامک برای استفاده از API.",
        "-108" => "IP به دلیل تلاش ناموفق مسدود شده است.",
        "-10" => "در متن ارسالی الگو لینک وجود دارد.",
        "-7" => "خطایی در شماره فرستنده خط خدماتی رخ داده است.",
        "-6" => "خطای داخلی وب‌سرویس ملی پیامک.",
        "-5" => "متن ارسالی با متغیرهای مشخص‌شده در الگوی پیش‌فرض همخوانی ندارد.",
        "-4" => "کد متن (BodyId) ارسالی صحیح نیست یا توسط مدیریت تایید نشده است.",
        "-3" => "خط ارسالی در سیستم ملی پیامک تعریف نشده است.",
        "-2" => "محدودیت در تعداد شماره گیرنده.",
        "-1" => "دسترسی برای استفاده از وب‌سرویس ارسال خدماتی (الگو) غیرفعال است.",
        "0" => "نام کاربری یا ApiKey (رمز عبور) اشتباه است.",
        "2" => "اعتبار پیامک کافی نیست.",
        "3" => "محدودیت در ارسال روزانه.",
        "4" => "محدودیت در حجم ارسال.",
        "5" => "شماره فرستنده معتبر نیست.",
        "6" => "سامانه ملی پیامک در حال بروزرسانی است.",
        "7" => "متن پیامک حاوی کلمه فیلترشده است (برای رفع فیلتر از خط خدماتی / الگوی تاییدشده با SMS_FIELD_INSPECTION_BODY_ID استفاده کنید).",
        "9" => "ارسال از خطوط عمومی از طریق وب‌سرویس امکان‌پذیر نیست.",
        "10" => "کاربر مورد نظر در سامانه پیامک فعال نیست.",
        "11" => "پیامک ارسال نشد.",
        "12" => "مدارک کاربر در سامانه پیامک کامل نیست.",
        "14" => "متن پیامک حاوی لینک است.",
        "15" => "عدم وجود «لغو11» در انتهای متن پیامک.",
        "16" => "شماره گیرنده‌ای یافت نشد.",
        "17" => "متن پیامک خالی است.",
        "18" => "شماره موبایل گیرنده معتبر نیست.",
        _ => $"خطا در ارسال پیامک (Value={value}, Status={strRetStatus})"
    };
}
