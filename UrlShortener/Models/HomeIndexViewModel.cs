using UrlShortener.Models;

namespace UrlShortener.Models {
    public class HomeIndexViewModel {
        public string Url { get; set; } = string.Empty;
        public string ShortUrl { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = string.Empty;
        public IReadOnlyList<UrlManager> RecentUrls { get; set; } = Array.Empty<UrlManager>();
        public int TotalCount { get; set; }
        public bool StoreUnavailable { get; set; }
    }
}
