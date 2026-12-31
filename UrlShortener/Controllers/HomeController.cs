using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Cryptography;
using UrlShortener.Data;
using UrlShortener.Models;

namespace UrlShortener.Controllers {
    public class HomeController : Controller {
        private const string ShortCodeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        private const int ShortCodeLength = 8;
        private const int MaxShortCodeAttempts = 12;
        private const int MaxUrlLength = 2048;
        private const int RecentLinksLimit = 10;

        private readonly ApplicationDbContext db;
        private readonly ILogger<HomeController>? logger;

        public HomeController(ApplicationDbContext _db, ILogger<HomeController>? _logger = null) {
            db = _db;
            logger = _logger;
        }

        [HttpGet]
        public IActionResult Index(UrlManager? obj = null) {
            var model = BuildIndexViewModel(obj?.Url, obj?.ShortUrl);
            return View(model);
        }

        [HttpGet]
        public IActionResult Create() {
            return View(new UrlManager());
        }

        // POST : Create URL
        [HttpPost, ActionName("Index")]
        [ValidateAntiForgeryToken]
        public IActionResult CreateShortUrl(UrlManager obj) {
            var trimmedUrl = obj.Url?.Trim() ?? string.Empty;
            obj.Url = trimmedUrl;

            if (!IsValidHttpUrl(trimmedUrl)) {
                ModelState.AddModelError(nameof(obj.Url), "Please enter a valid http:// or https:// URL.");
                return View(BuildIndexViewModel(trimmedUrl, null));
            }

            if (trimmedUrl.Length > MaxUrlLength) {
                ModelState.AddModelError(nameof(obj.Url), $"URL must be {MaxUrlLength} characters or fewer.");
                return View(BuildIndexViewModel(trimmedUrl, null));
            }

            try {
                var shortCode = GenerateUniqueShortCode();
                if (shortCode == null) {
                    ModelState.AddModelError(string.Empty, "Could not generate a unique short code. Please try again.");
                    return View(BuildIndexViewModel(trimmedUrl, null));
                }

                var urlObj = new UrlManager {
                    Url = trimmedUrl,
                    ShortUrl = shortCode
                };

                db.Urls.Add(urlObj);
                db.SaveChanges();

                var displayObj = new UrlManager {
                    Url = trimmedUrl,
                    ShortUrl = $"{GetBaseUrl()}/SUrl/{shortCode}"
                };
                return RedirectToAction(nameof(Index), displayObj);
            } catch (Exception ex) when (ex is DbUpdateException || ex is InvalidOperationException || ex is System.Data.Common.DbException) {
                logger?.LogError(ex, "Failed to persist shortened URL.");
                ModelState.AddModelError(string.Empty, "Could not save your link right now. Verify the database connection and try again.");
                return View(BuildIndexViewModel(trimmedUrl, null, storeUnavailable: true));
            }
        }

        [HttpGet]
        public IActionResult RedirectToOriginalUrl(string shortUrl) {
            if (string.IsNullOrWhiteSpace(shortUrl)) { return NotFound(); }

            var trimmedCode = shortUrl.Trim();
            var urlObj = db.Urls.AsNoTracking().FirstOrDefault(u => u.ShortUrl == trimmedCode);
            if (urlObj == null || !IsValidHttpUrl(urlObj.Url)) { return NotFound(); }

            return Redirect(urlObj.Url);
        }

        [HttpGet]
        public IActionResult HttpStatus(int code) {
            Response.StatusCode = code;
            if (code == StatusCodes.Status404NotFound) {
                return View("NotFound");
            }
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public static bool IsValidHttpUrl(string? value) {
            if (string.IsNullOrWhiteSpace(value)) { return false; }
            var trimmed = value.Trim();
            return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && !string.IsNullOrWhiteSpace(uri.Host);
        }

        public static string GenerateShortCode(int length = ShortCodeLength) {
            if (length <= 0) {
                throw new ArgumentOutOfRangeException(nameof(length), "Short code length must be positive.");
            }

            var chars = new char[length];
            for (var i = 0; i < length; i++) {
                chars[i] = ShortCodeAlphabet[RandomNumberGenerator.GetInt32(ShortCodeAlphabet.Length)];
            }
            return new string(chars);
        }

        private string? GenerateUniqueShortCode() {
            for (var attempt = 0; attempt < MaxShortCodeAttempts; attempt++) {
                var candidate = GenerateShortCode(ShortCodeLength);
                if (!db.Urls.Any(u => u.ShortUrl == candidate)) {
                    return candidate;
                }
            }
            return null;
        }

        private string GetBaseUrl() {
            var scheme = string.IsNullOrEmpty(Request?.Scheme) ? "https" : Request.Scheme;
            var host = Request?.Host.HasValue == true ? Request.Host.Value : "localhost";
            return $"{scheme}://{host}".TrimEnd('/');
        }

        private HomeIndexViewModel BuildIndexViewModel(string? url, string? shortUrl, bool storeUnavailable = false) {
            var model = new HomeIndexViewModel {
                Url = url ?? string.Empty,
                ShortUrl = shortUrl ?? string.Empty,
                BaseUrl = GetBaseUrl(),
                StoreUnavailable = storeUnavailable
            };

            if (storeUnavailable) {
                return model;
            }

            try {
                model.TotalCount = db.Urls.AsNoTracking().Count();
                model.RecentUrls = db.Urls.AsNoTracking()
                    .OrderByDescending(u => u.Id)
                    .Take(RecentLinksLimit)
                    .ToList();
            } catch (Exception ex) when (ex is InvalidOperationException || ex is System.Data.Common.DbException || ex is TimeoutException) {
                logger?.LogWarning(ex, "Could not load recent shortened URLs.");
                model.StoreUnavailable = true;
            }

            return model;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
