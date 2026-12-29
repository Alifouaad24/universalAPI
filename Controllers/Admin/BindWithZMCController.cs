using AinAlfahd.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Universal_server.Data;
using Universal_server.Models;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class BindWithZMCController : ControllerBase
    {
        private readonly IMemoryCache _cache;
        private readonly UniversalDbContext db;

        private const string BaseUrl = "https://oic.zmc-iraq.com";

        public BindWithZMCController(IMemoryCache cache, UniversalDbContext db)
        {
            _cache = cache;
            this.db = db;
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] ZMCLoginRequest model)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Username and password are required."
                });
            }

            var cookies = new CookieContainer();

            var handler = new HttpClientHandler
            {
                CookieContainer = cookies,
                UseCookies = true,
                AllowAutoRedirect = false
            };

            using var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            try
            {
                var loginData = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["username"] = model.Username,
                        ["password"] = model.Password,
                        ["loginButton"] = "1"
                    });

                using var response = await client.PostAsync(
                    $"{BaseUrl}/signin.php",
                    loginData);

                var currentUri = response.RequestMessage?.RequestUri
                                 ?? new Uri($"{BaseUrl}/signin.php");

                var statusCode = response.StatusCode;

                // Follow redirects manually, keeping the same PHP session.
                for (int i = 0; i < 5 && IsRedirect(statusCode); i++)
                {
                    var location = response.Headers.Location;

                    if (location == null)
                        break;

                    var nextUri = location.IsAbsoluteUri
                        ? location
                        : new Uri(currentUri, location);

                    // Do not follow redirects to external domains.
                    if (nextUri.Host != new Uri(BaseUrl).Host ||
                        nextUri.Scheme != Uri.UriSchemeHttps)
                    {
                        return StatusCode(502, new
                        {
                            success = false,
                            message = "Unexpected external redirect."
                        });
                    }

                    response.Dispose();

                    using var nextRequest = new HttpRequestMessage(
                        HttpMethod.Get, nextUri);

                    var nextResponse = await client.SendAsync(nextRequest);

                    // Capture final response information.
                    currentUri = nextUri;
                    statusCode = nextResponse.StatusCode;

                    // Keep redirect handling simple and bounded.
                    if (IsRedirect(statusCode))
                    {
                        var nextLocation = nextResponse.Headers.Location;
                        nextResponse.Dispose();

                        if (nextLocation == null)
                            break;

                        currentUri = nextLocation.IsAbsoluteUri
                            ? nextLocation
                            : new Uri(currentUri, nextLocation);

                        using var redirectRequest =
                            new HttpRequestMessage(HttpMethod.Get, currentUri);

                        nextResponse = await client.SendAsync(redirectRequest);
                        statusCode = nextResponse.StatusCode;
                    }

                    var finalContent = await nextResponse.Content.ReadAsStringAsync();

                    var stillOnLoginPage =
                        currentUri.AbsolutePath.Contains(
                            "signin.php",
                            StringComparison.OrdinalIgnoreCase);

                    var loginFormDetected =
                        Regex.IsMatch(finalContent,
                            @"name\s*=\s*[""']password[""']",
                            RegexOptions.IgnoreCase);

                    var success = (int)statusCode >= 200 &&
                                  (int)statusCode < 300 &&
                                  !stillOnLoginPage &&
                                  !loginFormDetected;

                    if (!success)
                    {
                        return Ok(new
                        {
                            success = false,
                            message = "Login could not be verified.",
                            statusCode = (int)statusCode,
                            finalUrl = currentUri.ToString()
                        });
                    }

                    var sessionKey = Guid.NewGuid().ToString("N");

                    _cache.Set(
                        $"ZMC_SESSION_{sessionKey}",
                        cookies,
                        TimeSpan.FromHours(2));

                    return Ok(new
                    {
                        success = true,
                        message = "Login appears successful.",
                        sessionKey,
                        statusCode = (int)statusCode,
                        finalUrl = currentUri.ToString()
                    });
                }

                return Ok(new
                {
                    success = false,
                    message = "Unexpected login response.",
                    statusCode = (int)statusCode,
                    finalUrl = currentUri.ToString()
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
        }

        private static bool IsRedirect(HttpStatusCode status)
        {
            return status == HttpStatusCode.MovedPermanently ||
                   status == HttpStatusCode.Redirect ||
                   status == HttpStatusCode.SeeOther ||
                   status == HttpStatusCode.TemporaryRedirect ||
                   status == HttpStatusCode.PermanentRedirect;
        }

        [HttpGet("TestSession/{sessionKey}")]
        public async Task<IActionResult> TestSession(string sessionKey)
        {
            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            using var handler = new HttpClientHandler
            {
                CookieContainer = cookies,
                UseCookies = true,
                AllowAutoRedirect = false
            };

            using var client = new HttpClient(handler);

            try
            {
                var response = await client.GetAsync(
                    $"{BaseUrl}/index.php");

                var body = await response.Content.ReadAsStringAsync();

                var redirectedToLogin =
                    response.Headers.Location?.ToString()
                        .Contains("signin.php",
                            StringComparison.OrdinalIgnoreCase) == true;

                var loginFormDetected = Regex.IsMatch(
                    body,
                    @"name\s*=\s*[""']password[""']",
                    RegexOptions.IgnoreCase);

                var validSession =
                    response.IsSuccessStatusCode &&
                    !redirectedToLogin &&
                    !loginFormDetected &&
                    !response.RequestMessage!.RequestUri!.AbsolutePath
                        .Contains("signin.php",
                            StringComparison.OrdinalIgnoreCase);

                return Ok(new
                {
                    success = validSession,
                    statusCode = (int)response.StatusCode,
                    hasSessionCookie = cookies.GetCookies(
                        new Uri(BaseUrl))["PHPSESSID"] != null
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }


        [HttpPost("CreateCustomer/{sessionKey}")]
        public async Task<IActionResult> CreateCustomer(
            string sessionKey,
            [FromBody] ZMCCustomerCreateRequest model)
        {
            if (string.IsNullOrWhiteSpace(sessionKey))
                return BadRequest(new { success = false, message = "Session key is required." });

            if (string.IsNullOrWhiteSpace(model.SFullname))
                return BadRequest(new { success = false, message = "Customer name is required." });

            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            // الهاتف بدون الفاصلة (للحفظ المحلي والبحث)
            var cleanPhone = model.CPhone?.Trim().TrimEnd(',');

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true,
                    AllowAutoRedirect = false
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(30)
                };

                using var form = new MultipartFormDataContent();

                var fields = new Dictionary<string, string>
                {
                    ["type"] = "create",
                    ["SFullname"] = model.SFullname,
                    ["SEmail"] = model.SEmail ?? "",
                    // ZMC يخزن الأرقام كقائمة مفصولة بفواصل، فيضيف فاصلة في آخر الرقم
                    ["CPhone"] = string.IsNullOrWhiteSpace(cleanPhone) ? "" : cleanPhone + ",",
                    ["SPhone"] = model.SPhone?.Trim() ?? "",
                    ["SLogo"] = model.SLogo ?? "",
                    ["SCusType"] = model.SCusType ?? "0",
                    ["add_business_type"] = model.AddBusinessType ?? "Individual",
                    ["add_company_name"] = model.AddCompanyName ?? "",
                    ["add_company_address"] = model.AddCompanyAddress ?? "",
                    ["add_company_representative"] = model.AddCompanyRepresentative ?? "",
                    ["add_company_representatives_phone_number"] = model.AddCompanyRepresentativesPhoneNumber ?? "",
                    ["add_company_delivery_address"] = model.AddCompanyDeliveryAddress ?? "",
                    ["add_company_representative_for_receipt"] = model.AddCompanyRepresentativeForReceipt ?? "",
                    ["add_company_receivers_number"] = model.AddCompanyReceiversNumber ?? "",
                    ["add_company_warehouse"] = model.AddCompanyWarehouse ?? "",
                    ["add_company_warehouse_address"] = model.AddCompanyWarehouseAddress ?? "",
                    ["add_company_representative_at_warehouse"] = model.AddCompanyRepresentativeAtWarehouse ?? "",
                    ["add_company_related_contact_number"] = model.AddCompanyRelatedContactNumber ?? "",
                    ["SCountry"] = model.SCountry ?? "1",
                    ["SCity"] = model.SCity ?? "67",
                    ["SAddress"] = model.SAddress ?? "",
                    ["SBD"] = model.SBD ?? "",
                    ["preferedlang"] = model.PreferedLang ?? "0"
                };

                foreach (var field in fields)
                {
                    form.Add(
                        new StringContent(field.Value, Encoding.UTF8),
                        field.Key);
                }

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With", "XMLHttpRequest");

                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json");

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                using var response = await client.PostAsync(
                    $"{BaseUrl}/models/crud_customers.php",
                    form);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if ((int)response.StatusCode >= 300 &&
                    (int)response.StatusCode < 400)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "ZMC redirected the create request. Session may have expired."
                    });
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "ZMC customer creation failed.",
                        upstreamStatusCode = (int)response.StatusCode,
                        response = responseBody
                    });
                }

                // ZMC قد يرجع 200 ومعه success=false، فنتحقق من الجسم قبل الحفظ المحلي
                try
                {
                    using var doc = JsonDocument.Parse(responseBody);
                    var root = doc.RootElement;

                    var ok = root.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
                    var hasError = root.TryGetProperty("error", out var e)
                                   && e.ValueKind is not (JsonValueKind.Null or JsonValueKind.False);

                    if (!ok || hasError)
                        return Content(responseBody, "application/json", Encoding.UTF8);
                }
                catch (JsonException)
                {
                    return Content(responseBody, "application/json", Encoding.UTF8);
                }

                // رد الإنشاء لا يحتوي على كود العميل، فنبحث عنه في القائمة كما تفعل صفحة ZMC
                var zmcCustomerCode = await FindZmcCustomerCodeAsync(client, cleanPhone, model.SFullname);

                // ===== الحفظ المحلي =====
                await using var tx = await db.Database.BeginTransactionAsync();
                try
                {
                    var cityName = (model.SCityName ?? "").Trim();
                    Models.City? city = null;

                    if (!string.IsNullOrEmpty(cityName))
                    {
                        var normalized = cityName.ToLower();
                        city = await db.Cities
                            .FirstOrDefaultAsync(c => c.Zmc_CityName.Trim().ToLower() == normalized);

                        if (city == null)
                        {
                            city = new Models.City { Description = cityName };
                            await db.Cities.AddAsync(city);
                            await db.SaveChangesAsync();
                        }
                    }

                    var newCustomer = new GlobalCustomer
                    {
                        customerCode = zmcCustomerCode,
                        CustomerName = model.SFullname.Trim(),
                        CustomerMobile = cleanPhone,
                        CustomerEmail = model.SEmail,
                    };

                    await db.GlobalCustomers.AddAsync(newCustomer);
                    await db.SaveChangesAsync(); // حتى يتولد GlobalCustomerId

                    if (city != null || !string.IsNullOrWhiteSpace(model.SAddress))
                    {
                        var address = new Address
                        {
                            CityId = city?.CityId,
                            Land_Mark = model.SAddress,
                            GlobalCustomerId = newCustomer.GlobalCustomerId
                        };

                        await db.Addresses.AddAsync(address);
                        await db.SaveChangesAsync();
                    }

                    var bus_cust = new Buseness_Customer
                    {
                        Business_id = 28,
                        GlobalCustomerId = newCustomer.GlobalCustomerId
                    };

                    await db.Buseness_Customers.AddAsync(bus_cust);
                    await db.SaveChangesAsync();

                    await tx.CommitAsync();
                }
                catch (Exception ex)
                {
                    await tx.RollbackAsync();

                    // العميل أُنشئ في ZMC فعلًا، فنعيد نجاحًا مع تحذير بفشل الحفظ المحلي
                    return Ok(new
                    {
                        success = true,
                        localSaveFailed = true,
                        customerCode = zmcCustomerCode,
                        message = "Customer created in ZMC, but saving it locally failed.",
                        error = ex.InnerException?.Message ?? ex.Message
                    });
                }

                return Ok(new
                {
                    success = true,
                    error = false,
                    customerCode = zmcCustomerCode,
                    message = "Successfully created"
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
        }

        /// بعد الإنشاء: نبحث في قائمة ZMC برقم الهاتف (أو الاسم) ونأخذ كود العميل من المفتاح "0"
        private static async Task<string?> FindZmcCustomerCodeAsync(
            HttpClient client, string? phone, string name)
        {
            try
            {
                var search = !string.IsNullOrWhiteSpace(phone)
                    ? phone.Trim().TrimEnd(',')
                    : name.Trim();

                var parts = new List<string>
                {
                    "filtter_data=null", "draw=1", "type=load",
                    "start=0", "length=5",
                    "order[0][column]=7", "order[0][dir]=desc",
                    $"search[value]={Uri.EscapeDataString(search)}", "search[regex]=false"
                };

                for (int i = 0; i < 10; i++)
                {
                    parts.Add($"columns[{i}][data]={i}");
                    parts.Add($"columns[{i}][searchable]={(i == 0 ? "false" : "true")}");
                    parts.Add($"columns[{i}][orderable]={(i == 0 ? "false" : "true")}");
                }

                var body = await client.GetStringAsync(
                    $"{BaseUrl}/models/crud_customers.php?{string.Join("&", parts)}");

                using var doc = JsonDocument.Parse(body);
                if (!doc.RootElement.TryGetProperty("data", out var data) ||
                    data.ValueKind != JsonValueKind.Array ||
                    data.GetArrayLength() == 0)
                    return null;

                // نفضّل الصف الذي يطابق الاسم، وإلا نأخذ الأحدث
                foreach (var row in data.EnumerateArray())
                {
                    var rowName = row.TryGetProperty("1", out var n) ? n.GetString() : null;
                    if (string.Equals(rowName?.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)
                        && row.TryGetProperty("0", out var code))
                        return code.GetString();
                }

                return data[0].TryGetProperty("0", out var firstCode) ? firstCode.GetString() : null;
            }
            catch
            {
                return null; // الإنشاء نجح أصلًا، فلا نفشل الطلب بسبب هذه الخطوة
            }
        }


        [HttpGet("LoadCustomers/{sessionKey}")]
        public async Task<IActionResult> LoadCustomers(
            string sessionKey,
            [FromQuery] int draw = 1,
            [FromQuery] int start = 0,
            [FromQuery] int length = 50,
            [FromQuery] string? search = "",
            [FromQuery] string? filterData = "null",
            [FromQuery] int orderColumn = 7,
            [FromQuery] string orderDir = "desc")
        {
            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true,
                    AllowAutoRedirect = false
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(30)
                };

                var query = new StringBuilder();

                void Add(string key, string value)
                {
                    if (query.Length > 0)
                        query.Append('&');

                    query.Append(Uri.EscapeDataString(key));
                    query.Append('=');
                    query.Append(Uri.EscapeDataString(value));
                }

                Add("filtter_data", filterData ?? "null");
                Add("draw", draw.ToString());

                // DataTables columns: 0 to 9
                for (int i = 0; i < 10; i++)
                {
                    Add($"columns[{i}][data]", i.ToString());
                    Add($"columns[{i}][name]", "");
                    Add($"columns[{i}][searchable]",
                        (i == 0 ? "false" : "true"));
                    Add($"columns[{i}][orderable]",
                        (i == 0 ? "false" : "true"));
                    Add($"columns[{i}][search][value]", "");
                    Add($"columns[{i}][search][regex]", "false");
                }

                orderDir = orderDir.Equals(
                    "asc", StringComparison.OrdinalIgnoreCase)
                        ? "asc"
                        : "desc";

                orderColumn = Math.Clamp(orderColumn, 0, 9);

                Add("order[0][column]", orderColumn.ToString());
                Add("order[0][dir]", orderDir);

                Add("start", Math.Max(0, start).ToString());
                Add("length", Math.Clamp(length, 1, 500).ToString());
                Add("search[value]", search ?? "");
                Add("search[regex]", "false");
                Add("type", "load");
                Add("_", DateTimeOffset.UtcNow
                    .ToUnixTimeMilliseconds().ToString());

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With", "XMLHttpRequest");

                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json");

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                var url =
                    $"{BaseUrl}/models/crud_customers.php?{query}";

                using var response = await client.GetAsync(url);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if ((int)response.StatusCode >= 300 &&
                    (int)response.StatusCode < 400)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "ZMC redirected the request. Session may have expired."
                    });
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Failed to load customers.",
                        upstreamStatusCode = (int)response.StatusCode,
                        response = responseBody
                    });
                }

                return Content(
                    responseBody,
                    "application/json",
                    Encoding.UTF8);
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
        }


        /// يجلب الشحنات من ZMC. received: فارغ = الكل، false = غير المستلمة، true = المستلمة
        [HttpGet("LoadShipments/{sessionKey}")]
        public async Task<IActionResult> LoadShipments(
            string sessionKey,
            [FromQuery] int draw = 1,
            [FromQuery] int start = 0,
            [FromQuery] int length = 50,
            [FromQuery] string? search = "",
            [FromQuery] bool? received = null,
            [FromQuery] int orderColumn = 0,
            [FromQuery] string orderDir = "asc")
        {
            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true,
                    AllowAutoRedirect = false
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(30)
                };

                var query = new StringBuilder();

                void Add(string key, string value)
                {
                    if (query.Length > 0)
                        query.Append('&');

                    query.Append(Uri.EscapeDataString(key));
                    query.Append('=');
                    query.Append(Uri.EscapeDataString(value));
                }

                // الفلتر يُبنى هنا ولا يُستقبل من العميل، لأن ZMC يدخله في استعلام SQL
                var filter = received == null
                    ? "null"
                    : JsonSerializer.Serialize(new Dictionary<string, object>
                    {
                        ["cr.ISRECIEVED"] = new
                        {
                            value = received.Value ? "1" : "0",
                            clause = "=",
                            pre = "'",
                            post = "'"
                        }
                    });

                Add("filtter_data", filter);
                Add("draw", draw.ToString());

                // DataTables columns: 0 to 24
                for (int i = 0; i < 25; i++)
                {
                    Add($"columns[{i}][data]", i.ToString());
                    Add($"columns[{i}][name]", "");
                    Add($"columns[{i}][searchable]", "true");
                    Add($"columns[{i}][orderable]", "true");
                    Add($"columns[{i}][search][value]", "");
                    Add($"columns[{i}][search][regex]", "false");
                }

                orderDir = string.Equals(
                    orderDir, "desc", StringComparison.OrdinalIgnoreCase)
                        ? "desc"
                        : "asc";

                Add("order[0][column]", Math.Clamp(orderColumn, 0, 24).ToString());
                Add("order[0][dir]", orderDir);
                Add("start", Math.Max(0, start).ToString());
                Add("length", Math.Clamp(length, 1, 500).ToString());
                Add("search[value]", search ?? "");
                Add("search[regex]", "false");
                Add("type", "load");
                Add("_", DateTimeOffset.UtcNow
                    .ToUnixTimeMilliseconds().ToString());

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With", "XMLHttpRequest");

                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json");

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                using var response = await client.GetAsync(
                    $"{BaseUrl}/models/crud_agentshipment.php?{query}");

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if ((int)response.StatusCode >= 300 &&
                    (int)response.StatusCode < 400)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "ZMC redirected the request. Session may have expired."
                    });
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Failed to load shipments.",
                        upstreamStatusCode = (int)response.StatusCode
                    });
                }

                // ZMC يرجع نص استعلام SQL داخل الرد، فنحذفه قبل إرساله للواجهة
                if (JsonNode.Parse(responseBody) is not JsonObject json)
                    throw new JsonException("Expected a JSON object.");

                json.Remove("sql");

                return Content(
                    json.ToJsonString(),
                    "application/json",
                    Encoding.UTF8);
            }
            catch (JsonException)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "ZMC returned an unexpected response. Session may have expired."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
        }


        /// تفاصيل شحنة واحدة (منها total_weight و boxes_data). reference مثل B40661-12-9894123
        [HttpGet("GetShipmentDetails/{sessionKey}/{reference}")]
        public async Task<IActionResult> GetShipmentDetails(
            string sessionKey,
            string reference)
        {
            reference = reference.Trim();

            if (!Regex.IsMatch(reference, @"\A[A-Za-z0-9\-]{1,50}\z"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid shipment reference."
                });
            }

            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true,
                    AllowAutoRedirect = false
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(30)
                };

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With", "XMLHttpRequest");

                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json");

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                // علامتا التنصيص حول system جزء من القيمة كما ترسلها صفحة ZMC
                var url = $"{BaseUrl}/getTrack1.php" +
                          $"?cusRef={Uri.EscapeDataString(reference)}" +
                          $"&source={Uri.EscapeDataString("'system'")}" +
                          $"&random={Guid.NewGuid():N}";

                using var response = await client.GetAsync(url);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if ((int)response.StatusCode >= 300 &&
                    (int)response.StatusCode < 400)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "ZMC redirected the request. Session may have expired."
                    });
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Failed to load shipment details.",
                        upstreamStatusCode = (int)response.StatusCode
                    });
                }

                // ZMC يرجع مصفوفة فيها شحنة واحدة
                if (JsonNode.Parse(responseBody) is not JsonArray items)
                    throw new JsonException("Expected a JSON array.");

                if (items.Count == 0)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Shipment not found."
                    });
                }

                if (items[0] is not JsonObject shipment)
                    throw new JsonException("Expected a shipment object.");

                items.RemoveAt(0); // نفصل العنصر عن المصفوفة حتى نضعه في رد جديد
                shipment.Remove("query_status"); // نص استعلام SQL

                var result = new JsonObject
                {
                    ["success"] = true,
                    ["data"] = shipment
                };

                return Content(
                    result.ToJsonString(),
                    "application/json",
                    Encoding.UTF8);
            }
            catch (JsonException)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "ZMC returned an unexpected response. Session may have expired."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
        }


        [HttpGet("GetCities/{sessionKey}")]
        public async Task<IActionResult> GetCities(
            string sessionKey,
            [FromQuery] string countryId = "1")
        {
            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(30)
                };

                using var content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["type"] = "cityByCountry",
                        ["id"] = countryId
                    });

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With", "XMLHttpRequest");

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                using var response = await client.PostAsync(
                    $"{BaseUrl}/getCity.php", content);

                var html = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Failed to load cities."
                    });
                }

                var cities = Regex.Matches(
                    html,
                    @"<option\s+value\s*=\s*['""]([^'""]+)['""][^>]*>\s*<a[^>]*>(.*?)</a>\s*</option>",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline)
                    .Select(m => new
                    {
                        id = WebUtility.HtmlDecode(m.Groups[1].Value).Trim(),
                        name = WebUtility.HtmlDecode(
                            Regex.Replace(m.Groups[2].Value, "<.*?>", "")
                        ).Trim()
                    })
                    .ToList();

                return Ok(new
                {
                    success = true,
                    data = cities
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "Request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }


        [HttpPost("UploadCustomerDocument/{sessionKey}/{customerId}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> UploadCustomerDocument(string sessionKey, string customerId, IFormFile file)
        {
            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Session key is required."
                });
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Customer ID is required."
                });
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Please select a document."
                });
            }

            if (!_cache.TryGetValue(
                $"ZMC_SESSION_{sessionKey}",
                out CookieContainer? cookies) || cookies == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session not found or expired."
                });
            }

            try
            {
                using var handler = new HttpClientHandler
                {
                    CookieContainer = cookies,
                    UseCookies = true,
                    AllowAutoRedirect = false
                };

                using var client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromMinutes(2)
                };

                using var form = new MultipartFormDataContent();

                // Required operation (the typo "Docuemnt" is ZMC's own spelling, keep it)
                form.Add(
                    new StringContent("UploadCustomerDocuemnt"),
                    "OPERATION"
                );

                // Customer ID
                form.Add(
                    new StringContent(customerId),
                    "CusId"
                );

                // Document file
                await using var stream = file.OpenReadStream();

                using var fileContent = new StreamContent(stream);

                fileContent.Headers.ContentType =
                    new System.Net.Http.Headers.MediaTypeHeaderValue(
                        string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType
                    );

                // IMPORTANT: Keep the exact field name from ZMC.
                form.Add(
                    fileContent,
                    "uploadedDocumentFile[]",
                    Path.GetFileName(file.FileName)
                );

                client.DefaultRequestHeaders.Add(
                    "X-Requested-With",
                    "XMLHttpRequest"
                );

                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json, text/javascript, */*; q=0.01"
                );

                client.DefaultRequestHeaders.Referrer =
                    new Uri($"{BaseUrl}/index.php");

                using var response = await client.PostAsync(
                    $"{BaseUrl}/API/API.php",
                    form
                );

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if ((int)response.StatusCode >= 300 &&
                    (int)response.StatusCode < 400)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "ZMC redirected the request. Session may have expired."
                    });
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Failed to upload customer document.",
                        upstreamStatusCode = (int)response.StatusCode,
                        response = responseBody
                    });
                }

                // Return the original ZMC response.
                return Content(
                    responseBody,
                    "application/json",
                    Encoding.UTF8
                );
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new
                {
                    success = false,
                    message = "ZMC upload request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Could not connect to ZMC.",
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Unexpected error while uploading document.",
                    error = ex.Message
                });
            }
        }
    }

    public class ZMCLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }


    public class ZMCCustomerCreateRequest
    {
        public string SFullname { get; set; } = string.Empty;
        public string? SEmail { get; set; }

        public string? CPhone { get; set; }
        public string? SPhone { get; set; }
        public string? SLogo { get; set; }

        public string? SCusType { get; set; } = "0";
        public string? AddBusinessType { get; set; } = "Individual";

        public string? AddCompanyName { get; set; }
        public string? AddCompanyAddress { get; set; }
        public string? AddCompanyRepresentative { get; set; }

        public string? AddCompanyRepresentativesPhoneNumber { get; set; }
        public string? AddCompanyDeliveryAddress { get; set; }
        public string? AddCompanyRepresentativeForReceipt { get; set; }

        public string? AddCompanyReceiversNumber { get; set; }
        public string? AddCompanyWarehouse { get; set; }
        public string? AddCompanyWarehouseAddress { get; set; }

        public string? AddCompanyRepresentativeAtWarehouse { get; set; }
        public string? AddCompanyRelatedContactNumber { get; set; }

        public string? SCountry { get; set; } = "1";

        /// رقم المدينة في ZMC (مثل "67")
        public string? SCity { get; set; } = "67";

        /// اسم المدينة (مثل "Baghdad") للحفظ في قاعدتنا
        public string? SCityName { get; set; }

        public string? SAddress { get; set; }
        public string? SBD { get; set; }

        public string? PreferedLang { get; set; } = "0";
    }
}