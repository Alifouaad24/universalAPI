using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace Universal_server.Controllers.Admin
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutoScraperController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;
        private const string BaseUrl = "https://homedepot-scraper.omkar.cloud";
        private const string SheinBaseUrl = "https://shein-scraper.omkar.cloud";
        public AutoScraperController(IHttpClientFactory httpClientFactory, IConfiguration configuration, IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _cache = cache;
        }

        //[HttpGet("HomeDepotSearch")]
        //public async Task<IActionResult> HomeDepotSearch(
        //[FromQuery] string searchTerm,
        //[FromQuery] int page = 1,
        //[FromQuery] string? sortBy = null,
        //[FromQuery] decimal? minPrice = null,
        //[FromQuery] decimal? maxPrice = null)
        //{
        //    if (string.IsNullOrWhiteSpace(searchTerm))
        //        return BadRequest("search_term is required");

        //    var apiKey = _configuration["HomeDepotScraper:ApiKey"];
        //    if (string.IsNullOrWhiteSpace(apiKey))
        //        return StatusCode(500, new { message = "API key is not configured on the server" });

        //    var client = _httpClientFactory.CreateClient();
        //    client.DefaultRequestHeaders.Add("API-Key", apiKey); 

        //    var queryParams = new List<string>
        //{
        //    $"search_term={Uri.EscapeDataString(searchTerm)}",
        //    $"page={page}"
        //};

        //    if (!string.IsNullOrWhiteSpace(sortBy))
        //        queryParams.Add($"sort_by={Uri.EscapeDataString(sortBy)}");

        //    if (minPrice.HasValue)
        //        queryParams.Add($"min_price={minPrice.Value}");

        //    if (maxPrice.HasValue)
        //        queryParams.Add($"max_price={maxPrice.Value}");

        //    var url = $"{BaseUrl}/homedepot/search?{string.Join("&", queryParams)}";

        //    try
        //    {
        //        var response = await client.GetAsync(url);

        //        if (!response.IsSuccessStatusCode)
        //        {
        //            var errorContent = await response.Content.ReadAsStringAsync();
        //            return StatusCode((int)response.StatusCode, new
        //            {
        //                message = "Failed to fetch data from Home Depot scraper",
        //                details = errorContent
        //            });
        //        }

        //        var content = await response.Content.ReadAsStringAsync();
        //        return Content(content, "application/json");
        //    }
        //    catch (HttpRequestException ex)
        //    {
        //        return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
        //    }
        //    catch (TaskCanceledException)
        //    {
        //        return StatusCode(504, new { message = "Request timed out" });
        //    }
        //}

        [HttpGet("HomeDepotSearch")]
        public async Task<IActionResult> HomeDepotSearch(
           [FromQuery] string searchTerm,
           [FromQuery] int page = 1,
           [FromQuery] string? sortBy = null,
           [FromQuery] decimal? minPrice = null,
           [FromQuery] decimal? maxPrice = null,
           CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return BadRequest("search_term is required");

            //var checkItem = await _dbContext.Items.Where(i => i.UPC == searchTerm).FirstOrDefaultAsync();
            //if (checkItem != null)
            //{
            //    return Ok(new { message = "Item already exists in the database", itemId = checkItem.ItemId });
            //}

            var apiKey = _configuration["HomeDepotScraper:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { message = "API key is not configured on the server" });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("API-Key", apiKey);

            // ================= 1) طلب البحث =================
            var searchUrl = $"{BaseUrl}/products/search?query={Uri.EscapeDataString(searchTerm)}";

            try
            {
                var searchResponse = await client.GetAsync(searchUrl, cancellationToken);
                var searchContent = await searchResponse.Content.ReadAsStringAsync(cancellationToken);

                if (!searchResponse.IsSuccessStatusCode)
                {
                    return StatusCode((int)searchResponse.StatusCode, new
                    {
                        message = "Failed to fetch search results from Home Depot scraper",
                        details = searchContent
                    });
                }

                // ================= 2) استخراج item_id لأول منتج =================
                string? itemId;
                using (var doc = JsonDocument.Parse(searchContent))
                {
                    if (!doc.RootElement.TryGetProperty("products", out var products) ||
                        products.ValueKind != JsonValueKind.Array ||
                        products.GetArrayLength() == 0)
                    {
                        return NotFound(new { message = "No products found for this search term" });
                    }

                    var first = products[0];
                    if (!first.TryGetProperty("id", out var itemIdElement))
                        return StatusCode(502, new { message = "First product has no item_id" });

                    // item_id يأتي كنص، لكن نتعامل مع الرقم أيضاً احتياطاً
                    itemId = itemIdElement.ValueKind == JsonValueKind.Number
                        ? itemIdElement.GetRawText()
                        : itemIdElement.GetString();
                }

                if (string.IsNullOrWhiteSpace(itemId))
                    return StatusCode(502, new { message = "First product has an empty item_id" });

                // ================= 3) طلب تفاصيل المنتج =================
                var productUrl = $"{BaseUrl}/products/details?product={Uri.EscapeDataString(itemId)}";

                var productResponse = await client.GetAsync(productUrl, cancellationToken);
                var productContent = await productResponse.Content.ReadAsStringAsync(cancellationToken);

                if (!productResponse.IsSuccessStatusCode)
                {
                    return StatusCode((int)productResponse.StatusCode, new
                    {
                        message = "Failed to fetch product details from Home Depot scraper",
                        itemId,
                        details = productContent
                    });
                }
                // ================= 4) أخذ أعلى دقة من كل مجموعة صور =================
                var root = JsonNode.Parse(productContent) as JsonObject;
                var productNode = root?["product"] as JsonObject;
                if (productNode is null)
                    return StatusCode(502, new { message = "Invalid product JSON" });

                // الصور هنا قائمة كائنات فيها link و template؛ نأخذ أعلى دقة من template
                var largeImages = new JsonArray();

                if (productNode["images"] is JsonArray imgs)
                {
                    foreach (var img in imgs)
                    {
                        if (img is not JsonObject io) continue;

                        // template فيه <SIZE>؛ نضع 1000 لأعلى دقة، وإلا نأخذ link كما هو
                        var template = io["template"]?.GetValue<string>();
                        var link = io["link"]?.GetValue<string>();

                        var best = !string.IsNullOrWhiteSpace(template)
                            ? template.Replace("<SIZE>", "1000")
                            : link;

                        if (!string.IsNullOrWhiteSpace(best))
                            largeImages.Add(best);
                    }
                }

                productNode["images"] = largeImages;

                return Content(productNode.ToJsonString(), "application/json");

            }
            catch (JsonException ex)
            {
                return StatusCode(502, new { message = "Invalid JSON returned from search API", error = ex.Message });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(504, new { message = "Request timed out" });
            }
        }


        [HttpGet("SheinProductIdSearchByBing")]
        public async Task<IActionResult> SheinProductIdSearchByBing(
         [FromQuery] string searchTerm,
         [FromQuery] string market = "en-US",
         [FromQuery] string country = "us",
         [FromQuery] string language = "en",
         [FromQuery] string currency = "usd",
         CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return BadRequest("search_term is required");

            var apiKey = _configuration["BingScraper:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { message = "API key is not configured on the server" });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("API-Key", apiKey);

            var searchUrl = $"https://bing-scraper.omkar.cloud/bing/web" +
                            $"?query={Uri.EscapeDataString(searchTerm)}" +
                            $"&market={Uri.EscapeDataString(market)}";

            try
            {
                var response = await client.GetAsync(searchUrl, cancellationToken);
                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, new
                    {
                        message = "Failed to fetch search results from Bing scraper",
                        details = content
                    });
                }

                string? productId = null;

                using (var doc = JsonDocument.Parse(content))
                {
                    if (!doc.RootElement.TryGetProperty("results", out var results) ||
                        results.ValueKind != JsonValueKind.Array ||
                        results.GetArrayLength() == 0)
                    {
                        return NotFound(new { message = "No results found for this search term" });
                    }

                    // رابط منتج SHEIN بينتهي بـ  -p-421445903.html
                    var regex = new Regex(@"-p-(\d+)\.html", RegexOptions.IgnoreCase);

                    foreach (var result in results.EnumerateArray())
                    {
                        if (!result.TryGetProperty("url", out var urlElement)) continue;

                        var url = urlElement.GetString();
                        if (string.IsNullOrWhiteSpace(url) ||
                            !url.Contains("shein.", StringComparison.OrdinalIgnoreCase))
                            continue;

                        var match = regex.Match(url);
                        if (match.Success)
                        {
                            productId = match.Groups[1].Value;
                            break;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(productId))
                    return NotFound(new { message = "No SHEIN product found in search results" });

                // ===== تنفيذ SheinSearchBYSKU بالرقم اللي طلع =====
                // ===== طلب التفاصيل مباشرة بالرقم اللي طلع =====
                var sheinApiKey = _configuration["SheinScraper:ApiKey"];
                if (string.IsNullOrWhiteSpace(sheinApiKey))
                    return StatusCode(500, new { message = "Shein API key is not configured on the server" });

                var sheinClient = _httpClientFactory.CreateClient();
                sheinClient.Timeout = TimeSpan.FromMinutes(3);

                var goodsId = productId;

                var detailsParams = new List<string>
                {
                    $"product={Uri.EscapeDataString(goodsId)}",
                    $"country={Uri.EscapeDataString(country)}",
                    $"language={Uri.EscapeDataString(language)}",
                    $"currency={Uri.EscapeDataString(currency)}"
                };

                var detailsUrl = $"{SheinBaseUrl}/products/details?{string.Join("&", detailsParams)}";
                var (detailsOk, detailsStatus, detailsBody) = await SendSheinRequest(sheinClient, detailsUrl, sheinApiKey);

                if (!detailsOk)
                    return StatusCode(detailsStatus, new
                    {
                        message = "Failed to fetch product details from Shein scraper",
                        goodsId,
                        details = detailsBody
                    });

                return Content(detailsBody, "application/json");
            }
            catch (JsonException ex)
            {
                return StatusCode(502, new { message = "Invalid JSON returned from search API", error = ex.Message });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(504, new { message = "Request timed out" });
            }
        }

        [HttpGet("SheinCartProducts")]
        public async Task<IActionResult> SheinCartProducts(
         [FromQuery] string link,
         [FromQuery] string language = "ar",
         [FromQuery] string currency = "USD",
        CancellationToken cancellationToken = default)
        {
            var inddex = link.IndexOf("https");
            link = link.Substring(inddex);
            if (string.IsNullOrWhiteSpace(link))
                return BadRequest(new { message = "link is required" });

            // التحقق من أن الرابط صحيح ويعود لـ Shein
            if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out var cartUri) ||
                (cartUri.Scheme != Uri.UriSchemeHttps && cartUri.Scheme != Uri.UriSchemeHttp) ||
                !cartUri.Host.Contains("shein", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "link must be a valid Shein cart link" });
            }

            var apiKey = _configuration["SheinScraper:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { message = "API key is not configured on the server" });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("API-Key", apiKey);
            client.Timeout = TimeSpan.FromSeconds(500); // جلب السلة قد يأخذ وقتاً أطول من البحث

            // var url = $"{SheinBaseUrl}/cart/products?link={Uri.EscapeDataString(cartUri.ToString())}&language=ar&currency=USD";
            var url = $"{SheinBaseUrl}/cart/products" +
                      $"?link={Uri.EscapeDataString(cartUri.AbsoluteUri)}" +
                      $"&language={Uri.EscapeDataString(language)}" +
                      $"&currency={Uri.EscapeDataString(currency.ToUpperInvariant())}";
            try
            {
                var response = await client.GetAsync(url, cancellationToken);
                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, new
                    {
                        message = "Failed to fetch cart products from Shein scraper",
                        details = content
                    });
                }

                return Content(content, "application/json");
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(504, new { message = "Request timed out" });
            }
        }

        //[HttpGet("SheinSearchBYSKU")]
        //public async Task<IActionResult> SheinSearchBYSKU(
        //    [FromQuery] string query,
        //    [FromQuery] int page = 1,
        //    [FromQuery] string? sort = null,
        //    [FromQuery] decimal? minPrice = null,
        //    [FromQuery] decimal? maxPrice = null)
        //{
        //    if (string.IsNullOrWhiteSpace(query))
        //        return BadRequest("query is required");

        //    var apiKey = _configuration["SheinScraper:ApiKey"];
        //    if (string.IsNullOrWhiteSpace(apiKey))
        //        return StatusCode(500, new { message = "API key is not configured on the server" });

        //    var client = _httpClientFactory.CreateClient();
        //    client.DefaultRequestHeaders.Add("API-Key", apiKey);

        //    var queryParams = new List<string>
        //    {
        //            $"product={Uri.EscapeDataString(query)}",
        //    };

        //    if (!string.IsNullOrWhiteSpace(sort))
        //        queryParams.Add($"sort={Uri.EscapeDataString(sort)}");

        //    if (minPrice.HasValue)
        //        queryParams.Add($"min_price={minPrice.Value}");

        //    if (maxPrice.HasValue)
        //        queryParams.Add($"max_price={maxPrice.Value}");

        //    var url = $"{SheinBaseUrl}/products/details?{string.Join("&", queryParams)}";

        //    try
        //    {
        //        var response = await client.GetAsync(url);

        //        if (!response.IsSuccessStatusCode)
        //        {
        //            var errorContent = await response.Content.ReadAsStringAsync();
        //            return StatusCode((int)response.StatusCode, new
        //            {
        //                message = "Failed to fetch data from Shein scraper",
        //                details = errorContent
        //            });
        //        }

        //        var content = await response.Content.ReadAsStringAsync();
        //        return Content(content, "application/json");
        //    }
        //    catch (HttpRequestException ex)
        //    {
        //        return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
        //    }
        //    catch (TaskCanceledException)
        //    {
        //        return StatusCode(504, new { message = "Request timed out" });
        //    }
        //}


        [HttpGet("SheinSearchBYSKU")]
        public async Task<IActionResult> SheinSearchBYSKU(
            [FromQuery] string query,
            [FromQuery] int page = 1,
            [FromQuery] string? sort = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string country = "us",
            [FromQuery] string language = "en",
            [FromQuery] string currency = "usd")
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("query is required");

            var apiKey = _configuration["SheinScraper:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { message = "API key is not configured on the server" });

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromMinutes(3);

            try
            {
                // ===== 1) البحث بالـ SKU =====
                var searchParams = new List<string>
                {
                    $"query={Uri.EscapeDataString(query.Trim())}",
                    $"page={page}"
                };
                if (!string.IsNullOrWhiteSpace(sort))
                    searchParams.Add($"sort={Uri.EscapeDataString(sort)}");
                if (minPrice.HasValue)
                    searchParams.Add($"min_price={minPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                if (maxPrice.HasValue)
                    searchParams.Add($"max_price={maxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

                var searchUrl = $"{SheinBaseUrl}/search/products?{string.Join("&", searchParams)}";
                var (searchOk, searchStatus, searchBody) = await SendSheinRequest(client, searchUrl, apiKey);

                if (!searchOk)
                    return StatusCode(searchStatus, new
                    {
                        message = "Failed to search Shein scraper",
                        details = searchBody
                    });

                // ===== 2) استخراج goods_id من أول نتيجة =====
                string? goodsId = null;
                using (var doc = JsonDocument.Parse(searchBody))
                {
                    if (doc.RootElement.TryGetProperty("results", out var results)
                        && results.ValueKind == JsonValueKind.Array
                        && results.GetArrayLength() > 0
                        && results[0].TryGetProperty("goods_id", out var idProp))
                    {
                        goodsId = idProp.ValueKind == JsonValueKind.Number
                            ? idProp.GetRawText()
                            : idProp.GetString();
                    }
                }

                if (string.IsNullOrWhiteSpace(goodsId))
                    return NotFound(new { message = $"No product found for '{query}'" });

                // ===== 3) طلب التفاصيل =====
                var detailsParams = new List<string>
                {
                    $"product={Uri.EscapeDataString(goodsId)}",
                    $"country={Uri.EscapeDataString(country)}",
                    $"language={Uri.EscapeDataString(language)}",
                    $"currency={Uri.EscapeDataString(currency)}"
                };

                var detailsUrl = $"{SheinBaseUrl}/products/details?{string.Join("&", detailsParams)}";
                var (detailsOk, detailsStatus, detailsBody) = await SendSheinRequest(client, detailsUrl, apiKey);

                if (!detailsOk)
                    return StatusCode(detailsStatus, new
                    {
                        message = "Failed to fetch product details from Shein scraper",
                        goodsId,
                        details = detailsBody
                    });

                return Content(detailsBody, "application/json");
            }
            catch (JsonException)
            {
                return StatusCode(502, new { message = "Invalid response from Shein scraper" });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new { message = "Request timed out" });
            }
        }




        private static async Task<(bool ok, int status, string body)> SendSheinRequest(
            HttpClient client, string url, string apiKey)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("API-Key", apiKey);

            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, (int)response.StatusCode, body);
        }

        [HttpGet("SheinProductDetailsByURL")]
        public async Task<IActionResult> SheinProductDetailsByURL([FromQuery] string product)
        {
            if (string.IsNullOrWhiteSpace(product))
                return BadRequest("product is required");

            var apiKey = _configuration["SheinScraper:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return StatusCode(500, new { message = "API key is not configured on the server" });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("API-Key", apiKey);

            var url = $"{SheinBaseUrl}/products/details?product={Uri.EscapeDataString(product)}";

            try
            {
                var response = await client.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    return StatusCode((int)response.StatusCode, new
                    {
                        message = "Failed to fetch data from Shein scraper",
                        details = errorContent
                    });
                }

                var content = await response.Content.ReadAsStringAsync();
                return Content(content, "application/json");
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { message = "Error contacting external API", error = ex.Message });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new { message = "Request timed out" });
            }
        }


        /////////////////////////////////////////////////////
        [HttpPost("ClassyCart")]
        public async Task<IActionResult> ClassyCart([FromBody] SheinCartLinkRequest req)
        {
            var link = req.Link?.Trim();
            if (string.IsNullOrWhiteSpace(link) ||
                !Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
                !uri.Host.EndsWith("shein.com", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { success = false, message = "Please send a valid SHEIN cart link." });
            }

            var cacheKey = $"CLASSY_CART_{link}";
            if (_cache.TryGetValue(cacheKey, out object? cached))
                return Ok(cached);

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

            try
            {
                using var response = await client.PostAsJsonAsync(
                    "https://classyshop-iq.pages.dev/api/cart",
                    new { link });

                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Cart service returned an error.",
                        upstreamStatusCode = (int)response.StatusCode,
                        details = body.Length > 500 ? body[..500] : body
                    });
                }

                using var doc = JsonDocument.Parse(body);

                if (!doc.RootElement.TryGetProperty("cart", out var cart) ||
                    !cart.TryGetProperty("items", out var items) ||
                    items.ValueKind != JsonValueKind.Array)
                {
                    return StatusCode(502, new { success = false, message = "Unexpected cart response." });
                }

                var mapped = new List<object>();

                foreach (var it in items.EnumerateArray())
                {
                    string? Str(string name) =>
                        it.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : null;

                    decimal? Usd(string name) =>
                        it.TryGetProperty(name, out var v) && v.TryGetDecimal(out var cents) ? cents / 100m : null;

                    var sale = Usd("appUsdCents");
                    var retail = Usd("retailUsdCents") ?? sale;

                    // "XL / أزرق ضبابي" → ["XL", "أزرق ضبابي"] حتى يستخرج Angular المقاس واللون
                    var options = (Str("attr") ?? "")
                        .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToArray();

                    var image = Str("image");

                    // نفس شكل عنصر SHEIN الذي تقرأه productFromCartItem
                    mapped.Add(new
                    {
                        name = Str("name"),
                        sku = Str("goodsSn"),          // الـ SKU المعروف مثل sz2605271900...
                        goods_id = Str("goodsId"),
                        sku_code = Str("sku"),
                        image,
                        images = image is null ? Array.Empty<string>() : new[] { image },
                        link = Str("goodsId") is { } gid ? $"https://us.shein.com/product-p-{gid}.html" : null,
                        options,
                        in_stock = true,
                        availability = "available",
                        pricing = new
                        {
                            sale_price = new { amount = sale, currency = "USD" },
                            retail_price = new { amount = retail, currency = "USD" },
                            discount_percent = it.TryGetProperty("discountPercent", out var d) && d.TryGetInt32(out var dp) ? dp : 0
                        }
                    });
                }

                var result = new
                {
                    success = true,
                    groupId = cart.TryGetProperty("groupId", out var g) ? g.GetString() : null,
                    priceCountry = cart.TryGetProperty("priceCountry", out var pc) ? pc.GetString() : null,
                    count = mapped.Count,
                    items = mapped
                };

                _cache.Set(cacheKey, result, TimeSpan.FromMinutes(10));
                return Ok(result);
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, new { success = false, message = "Cart service timed out." });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new { success = false, message = "Could not reach cart service.", error = ex.Message });
            }
            catch (JsonException)
            {
                return StatusCode(502, new { success = false, message = "Invalid response from cart service." });
            }
        }

        /// نسمح فقط بنطاقات SHEIN حتى لا يُستخدم الـ endpoint لطلب أي موقع (حماية SSRF)
        private static bool IsSheinHost(Uri uri) =>
            uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host.Equals("shein.com", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.EndsWith(".shein.com", StringComparison.OrdinalIgnoreCase));
    }
}


public class SheinCartLinkRequest
{
    public string Link { get; set; } = string.Empty;
}