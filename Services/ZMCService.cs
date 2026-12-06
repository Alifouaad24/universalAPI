using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Universal_server.Services
{
    /// إعدادات ZMC (من appsettings.json → قسم "Zmc")
    public class ZmcOptions
    {
        public string BaseUrl { get; set; } = "https://oic.zmc-iraq.com";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string DefaultCountryId { get; set; } = "1";
        public string DefaultCityId { get; set; } = "67";
    }

    public record ZmcCreateResult(bool Success, string? CustomerCode, string? Error);

    /// <summary>
    /// تسجيل دخول تلقائي على ZMC بحساب النظام، وإنشاء زبون وإرجاع كوده.
    /// الجلسة (الكوكيز) محفوظة بالكاش، وإذا انتهت يعيد تسجيل الدخول مرة وحدة تلقائياً.
    /// </summary>
    public class ZmcService
    {
        private const string SessionCacheKey = "ZMC_SYSTEM_SESSION";
        private static readonly SemaphoreSlim LoginLock = new(1, 1);

        private readonly IMemoryCache _cache;
        private readonly ZmcOptions _opt;
        private readonly ILogger<ZmcService> _logger;
        private readonly Uri _baseUri;

        public ZmcService(IMemoryCache cache, IOptions<ZmcOptions> options, ILogger<ZmcService> logger)
        {
            _cache = cache;
            _opt = options.Value;
            _logger = logger;
            _baseUri = new Uri(_opt.BaseUrl.TrimEnd('/') + "/");
        }

        // =====================================================================
        // إنشاء زبون
        // =====================================================================

        /// <summary>
        /// ينشئ الزبون على ZMC ويرجع كوده.
        /// إذا الزبون موجود أصلاً على ZMC (نفس الاسم والهاتف) بيرجع كوده بدون ما ينشئ نسخة تانية.
        /// </summary>
        public async Task<ZmcCreateResult> CreateCustomerAsync(
            string name,
            string? phone,
            string? email = null,
            string? address = null,
            string? zmcCityId = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                return new(false, null, "Customer name is required.");

            var cleanPhone = phone?.Trim().TrimEnd(',');

            try
            {
                // محاولتين: الثانية بعد إعادة تسجيل الدخول إذا الجلسة كانت منتهية
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    var cookies = await GetSessionAsync(forceLogin: attempt > 0, ct);
                    if (cookies == null)
                        return new(false, null, "ZMC login failed. Check Zmc:Username / Zmc:Password.");

                    using var client = CreateClient(cookies, ajax: true);

                    // 1) موجود أصلاً على ZMC؟
                    var existing = await FindCustomerCodeAsync(client, cleanPhone, name, requireNameMatch: true, ct);
                    if (existing.SessionExpired) { _cache.Remove(SessionCacheKey); continue; }
                    if (existing.Code != null)
                        return new(true, existing.Code, null);

                    // 2) إنشاء
                    using var form = new MultipartFormDataContent();
                    foreach (var f in BuildCreateFields(name, cleanPhone, email, address, zmcCityId))
                        form.Add(new StringContent(f.Value, Encoding.UTF8), f.Key);

                    using var response = await client.PostAsync(new Uri(_baseUri, "models/crud_customers.php"), form, ct);
                    var body = await response.Content.ReadAsStringAsync(ct);

                    if (IsRedirect(response.StatusCode) || LooksLikeLoginPage(body))
                    {
                        _cache.Remove(SessionCacheKey);
                        continue; // الجلسة منتهية → نعيد الدخول ونحاول مرة تانية
                    }

                    if (!response.IsSuccessStatusCode)
                        return new(false, null, $"ZMC returned {(int)response.StatusCode}: {Shorten(body)}");

                    if (!IsSuccessBody(body, out var error))
                        return new(false, null, error);

                    // 3) رد الإنشاء ما فيه الكود، فمنلاقيه من قائمة الزباين
                    var created = await FindCustomerCodeAsync(client, cleanPhone, name, requireNameMatch: false, ct);
                    return created.Code != null
                        ? new(true, created.Code, null)
                        : new(true, null, "Customer created in ZMC, but its code could not be found.");
                }

                return new(false, null, "ZMC session expired and re-login failed.");
            }
            catch (TaskCanceledException)
            {
                return new(false, null, "ZMC request timed out.");
            }
            catch (HttpRequestException ex)
            {
                return new(false, null, "Could not connect to ZMC: " + ex.Message);
            }
        }

        private Dictionary<string, string> BuildCreateFields(
            string name, string? cleanPhone, string? email, string? address, string? zmcCityId)
        {
            return new Dictionary<string, string>
            {
                ["type"] = "create",
                ["SFullname"] = name.Trim(),
                ["SEmail"] = email?.Trim() ?? "",
                // ZMC بيخزّن الأرقام كقائمة مفصولة بفواصل، فبيحط فاصلة بآخر الرقم
                ["CPhone"] = string.IsNullOrWhiteSpace(cleanPhone) ? "" : cleanPhone + ",",
                ["SPhone"] = "",
                ["SLogo"] = "",
                ["SCusType"] = "0",
                ["add_business_type"] = "Individual",
                ["add_company_name"] = "",
                ["add_company_address"] = "",
                ["add_company_representative"] = "",
                ["add_company_representatives_phone_number"] = "",
                ["add_company_delivery_address"] = "",
                ["add_company_representative_for_receipt"] = "",
                ["add_company_receivers_number"] = "",
                ["add_company_warehouse"] = "",
                ["add_company_warehouse_address"] = "",
                ["add_company_representative_at_warehouse"] = "",
                ["add_company_related_contact_number"] = "",
                ["SCountry"] = _opt.DefaultCountryId,
                ["SCity"] = string.IsNullOrWhiteSpace(zmcCityId) ? _opt.DefaultCityId : zmcCityId,
                ["SAddress"] = address?.Trim() ?? "",
                ["SBD"] = "",
                ["preferedlang"] = "0"
            };
        }

        // =====================================================================
        // البحث عن كود الزبون
        // =====================================================================

        private record FindResult(string? Code, bool SessionExpired);

        /// <param name="requireNameMatch">
        /// true: يرجع الكود بس إذا الاسم مطابق (للتحقق قبل الإنشاء).
        /// false: إذا ما في مطابقة بالاسم، ياخد أحدث صف (بعد الإنشاء مباشرة).
        /// </param>
        private async Task<FindResult> FindCustomerCodeAsync(
            HttpClient client, string? phone, string name, bool requireNameMatch, CancellationToken ct)
        {
            try
            {
                var search = !string.IsNullOrWhiteSpace(phone) ? phone.Trim().TrimEnd(',') : name.Trim();

                var parts = new List<string>
                {
                    "filtter_data=null", "draw=1", "type=load",
                    "start=0", "length=10",
                    "order[0][column]=7", "order[0][dir]=desc",
                    $"search[value]={Uri.EscapeDataString(search)}", "search[regex]=false"
                };
                for (int i = 0; i < 10; i++)
                {
                    parts.Add($"columns[{i}][data]={i}");
                    parts.Add($"columns[{i}][searchable]={(i == 0 ? "false" : "true")}");
                    parts.Add($"columns[{i}][orderable]={(i == 0 ? "false" : "true")}");
                }

                using var response = await client.GetAsync(
                    new Uri(_baseUri, $"models/crud_customers.php?{string.Join("&", parts)}"), ct);
                var body = await response.Content.ReadAsStringAsync(ct);

                if (IsRedirect(response.StatusCode) || LooksLikeLoginPage(body))
                    return new(null, SessionExpired: true);

                using var doc = JsonDocument.Parse(body);
                if (!doc.RootElement.TryGetProperty("data", out var data) ||
                    data.ValueKind != JsonValueKind.Array ||
                    data.GetArrayLength() == 0)
                    return new(null, false);

                foreach (var row in data.EnumerateArray())
                {
                    var rowName = row.TryGetProperty("1", out var n) ? n.ToString() : null;
                    if (string.Equals(StripHtml(rowName).Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)
                        && row.TryGetProperty("0", out var code))
                        return new(StripHtml(code.ToString()).Trim(), false);
                }

                if (requireNameMatch) return new(null, false);

                return data[0].TryGetProperty("0", out var firstCode)
                    ? new(StripHtml(firstCode.ToString()).Trim(), false)
                    : new(null, false);
            }
            catch (Exception ex) when (ex is JsonException or HttpRequestException)
            {
                _logger.LogWarning(ex, "ZMC customer lookup failed");
                return new(null, false);
            }
        }

        // =====================================================================
        // الجلسة وتسجيل الدخول
        // =====================================================================

        private async Task<CookieContainer?> GetSessionAsync(bool forceLogin, CancellationToken ct)
        {
            if (!forceLogin && _cache.TryGetValue(SessionCacheKey, out CookieContainer? cached) && cached != null)
                return cached;

            await LoginLock.WaitAsync(ct);
            try
            {
                // ممكن طلب تاني سجّل دخول بنفس اللحظة
                if (!forceLogin && _cache.TryGetValue(SessionCacheKey, out cached) && cached != null)
                    return cached;

                var cookies = await LoginAsync(ct);
                if (cookies != null)
                    _cache.Set(SessionCacheKey, cookies, TimeSpan.FromMinutes(90));
                return cookies;
            }
            finally
            {
                LoginLock.Release();
            }
        }

        private async Task<CookieContainer?> LoginAsync(CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(_opt.Username) || string.IsNullOrWhiteSpace(_opt.Password))
            {
                _logger.LogError("ZMC credentials are not configured (Zmc:Username / Zmc:Password).");
                return null;
            }

            var cookies = new CookieContainer();
            using var client = CreateClient(cookies, ajax: false);

            var currentUri = new Uri(_baseUri, "signin.php");
            using var loginData = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = _opt.Username,
                ["password"] = _opt.Password,
                ["loginButton"] = "1"
            });

            var response = await client.PostAsync(currentUri, loginData, ct);
            try
            {
                // نتبع التحويلات يدوياً بنفس الكوكيز، وما منطلع برّا دومين ZMC
                for (int i = 0; i < 5 && IsRedirect(response.StatusCode); i++)
                {
                    var location = response.Headers.Location;
                    if (location == null) break;

                    var next = location.IsAbsoluteUri ? location : new Uri(currentUri, location);
                    if (next.Host != _baseUri.Host)
                    {
                        _logger.LogWarning("ZMC login redirected to an external host: {Host}", next.Host);
                        return null;
                    }

                    response.Dispose();
                    currentUri = next;
                    response = await client.GetAsync(next, ct);
                }

                var body = await response.Content.ReadAsStringAsync(ct);
                var ok = response.IsSuccessStatusCode
                         && !currentUri.AbsolutePath.Contains("signin.php", StringComparison.OrdinalIgnoreCase)
                         && !LooksLikeLoginPage(body);

                if (!ok)
                {
                    _logger.LogWarning("ZMC login failed. Status {Status}, final URL {Url}",
                        (int)response.StatusCode, currentUri);
                    return null;
                }

                return cookies;
            }
            finally
            {
                response.Dispose();
            }
        }

        // =====================================================================
        // أدوات
        // =====================================================================

        private HttpClient CreateClient(CookieContainer cookies, bool ajax)
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = cookies,
                UseCookies = true,
                AllowAutoRedirect = false
            };

            var client = new HttpClient(handler, disposeHandler: true)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            if (ajax)
            {
                client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                client.DefaultRequestHeaders.Referrer = new Uri(_baseUri, "index.php");
            }

            return client;
        }

        private static bool IsRedirect(HttpStatusCode status) =>
            status is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or HttpStatusCode.SeeOther
                or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

        private static bool LooksLikeLoginPage(string? body) =>
            !string.IsNullOrEmpty(body) &&
            Regex.IsMatch(body, @"name\s*=\s*[""']password[""']", RegexOptions.IgnoreCase);

        /// ZMC ممكن يرجّع 200 ومعو success=false أو error
        private static bool IsSuccessBody(string body, out string? error)
        {
            error = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                var ok = root.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
                var hasError = root.TryGetProperty("error", out var e)
                               && e.ValueKind is not (JsonValueKind.Null or JsonValueKind.False);

                if (ok && !hasError) return true;

                error = root.TryGetProperty("message", out var m) ? m.ToString() : Shorten(body);
                return false;
            }
            catch (JsonException)
            {
                error = "Unexpected ZMC response: " + Shorten(body);
                return false;
            }
        }

        private static string StripHtml(string? s) =>
            WebUtility.HtmlDecode(Regex.Replace(s ?? "", "<.*?>", ""));

        private static string Shorten(string? s) =>
            string.IsNullOrEmpty(s) ? "" : (s.Length <= 300 ? s : s[..300] + "...");
    }
}