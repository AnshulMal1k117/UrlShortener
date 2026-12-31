using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Cryptography;
using UrlShortener.Data;
using UrlShortener.Models;

namespace UrlShortener.Controllers {
    public class HomeController : Controller {
        private const string ShortCodeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        private const int ShortCodeLength = 8;

        private readonly ApplicationDbContext db;

        public HomeController(ApplicationDbContext _db) { db = _db; }

        [HttpGet]
        public IActionResult Index(UrlManager obj) { return View(obj); }

        // POST : Create URL
        [HttpPost, ActionName("Index")]
        [ValidateAntiForgeryToken]
        public IActionResult CreateShortUrl(UrlManager obj) {
            if (!IsValidHttpUrl(obj.Url)) {
                ModelState.AddModelError(nameof(obj.Url), "Please enter a valid http:// or https:// URL.");
                return View(obj);
            }

            var shortCode = GenerateShortCode(ShortCodeLength);
            while (db.Urls.Any(u => u.ShortUrl == shortCode)) {
                shortCode = GenerateShortCode(ShortCodeLength);
            }

            var urlObj = new UrlManager() {
                Url = obj.Url,
                ShortUrl = shortCode
            };

            db.Urls.Add(urlObj);
            db.SaveChanges();

            var displayObj = new UrlManager() {
                Url = obj.Url,
                ShortUrl = $"{Request.Scheme}://{Request.Host.Value}/SUrl/{shortCode}"
            };
            return RedirectToAction(nameof(Index), displayObj);
        }

        public IActionResult RedirectToOriginalUrl(string shortUrl) {
            if (string.IsNullOrWhiteSpace(shortUrl)) { return NotFound(); }

            var urlObj = db.Urls.FirstOrDefault(u => u.ShortUrl == shortUrl);
            if (urlObj == null) { return NotFound(); }

            return Redirect(urlObj.Url);
        }

        public static bool IsValidHttpUrl(string? value) {
            return !string.IsNullOrWhiteSpace(value)
                && Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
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

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
