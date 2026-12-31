using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Controllers;
using UrlShortener.Data;
using UrlShortener.Models;
using Xunit;

namespace UrlShortener.Tests;

public class HomeControllerTests {
    private static ApplicationDbContext CreateDbContext() {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static HomeController CreateController(
        ApplicationDbContext db,
        string scheme = "https",
        string host = "short.example"
    ) {
        var controller = new HomeController(db) {
            ControllerContext = new ControllerContext {
                HttpContext = new DefaultHttpContext()
            }
        };
        controller.HttpContext.Request.Scheme = scheme;
        controller.HttpContext.Request.Host = new HostString(host);
        return controller;
    }

    [Theory]
    [InlineData("https://example.com/path?a=1", true)]
    [InlineData("  https://example.com/trimmed  ", true)]
    [InlineData("http://localhost:5276", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ftp://example.com", false)]
    [InlineData("/relative/path", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void IsValidHttpUrl_ValidatesSchemeAndFormat(string? input, bool expected) {
        Assert.Equal(expected, HomeController.IsValidHttpUrl(input));
    }

    [Fact]
    public void GenerateShortCode_ReturnsUrlSafeBase62() {
        var code = HomeController.GenerateShortCode(8);
        Assert.Equal(8, code.Length);
        Assert.All(code, ch => Assert.True(char.IsAsciiLetterOrDigit(ch), $"Unexpected character: {ch}"));
        Assert.Throws<ArgumentOutOfRangeException>(() => HomeController.GenerateShortCode(0));
    }

    [Fact]
    public void Index_ReturnsRecentLinksOrderedNewestFirst() {
        using var db = CreateDbContext();
        db.Urls.AddRange(
            new UrlManager { Url = "https://example.com/1", ShortUrl = "Code0001" },
            new UrlManager { Url = "https://example.com/2", ShortUrl = "Code0002" },
            new UrlManager { Url = "https://example.com/3", ShortUrl = "Code0003" }
        );
        db.SaveChanges();

        var controller = CreateController(db);
        var result = controller.Index(new UrlManager {
            Url = "https://example.com/3",
            ShortUrl = "https://short.example/SUrl/Code0003"
        });

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HomeIndexViewModel>(view.Model);
        Assert.Equal(3, model.TotalCount);
        Assert.Equal(3, model.RecentUrls.Count);
        Assert.Equal("Code0003", model.RecentUrls[0].ShortUrl);
        Assert.Equal("https://short.example/SUrl/Code0003", model.ShortUrl);
        Assert.Equal("https://short.example", model.BaseUrl);
        Assert.False(model.StoreUnavailable);
    }

    [Fact]
    public void Create_Get_ReturnsEmptyModelView() {
        using var db = CreateDbContext();
        var controller = CreateController(db);

        var result = controller.Create();
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<UrlManager>(view.Model);
        Assert.Equal(string.Empty, model.Url);
    }

    [Fact]
    public void CreateShortUrl_RejectsInvalidAndOversizedUrlsWithoutSaving() {
        using var db = CreateDbContext();
        var controller = CreateController(db);

        var invalidResult = controller.CreateShortUrl(new UrlManager { Url = "javascript:alert(1)" });
        var invalidView = Assert.IsType<ViewResult>(invalidResult);
        Assert.IsType<HomeIndexViewModel>(invalidView.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Empty(db.Urls);

        controller.ModelState.Clear();
        var tooLongUrl = "https://example.com/" + new string('a', 2050);
        var longResult = controller.CreateShortUrl(new UrlManager { Url = tooLongUrl });
        Assert.IsType<ViewResult>(longResult);
        Assert.False(controller.ModelState.IsValid);
        Assert.Empty(db.Urls);
    }

    [Theory]
    [InlineData("https", "short.example", "https://short.example/SUrl/")]
    [InlineData("http", "localhost:5276", "http://localhost:5276/SUrl/")]
    public void CreateShortUrl_TrimsPersistsAndFormatsShortUrlWithoutBrokenPort(
        string scheme,
        string host,
        string expectedPrefix
    ) {
        using var db = CreateDbContext();
        var controller = CreateController(db, scheme, host);

        var result = controller.CreateShortUrl(new UrlManager { Url = "  https://example.com/long  " });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(HomeController.Index), redirect.ActionName);

        var saved = Assert.Single(db.Urls);
        Assert.Equal("https://example.com/long", saved.Url);
        Assert.Equal(8, saved.ShortUrl.Length);
        Assert.All(saved.ShortUrl, ch => Assert.True(char.IsAsciiLetterOrDigit(ch)));

        var shortUrl = redirect.RouteValues?["ShortUrl"]?.ToString();
        Assert.Equal(expectedPrefix + saved.ShortUrl, shortUrl);
    }

    [Fact]
    public void RedirectToOriginalUrl_RedirectsOnHitAndReturns404OnMiss() {
        using var db = CreateDbContext();
        db.Urls.Add(new UrlManager { Url = "https://example.com/target", ShortUrl = "Ab12Cd34" });
        db.SaveChanges();

        var controller = CreateController(db);

        var hit = controller.RedirectToOriginalUrl("Ab12Cd34");
        var redirect = Assert.IsType<RedirectResult>(hit);
        Assert.Equal("https://example.com/target", redirect.Url);

        Assert.IsType<NotFoundResult>(controller.RedirectToOriginalUrl("missing1"));
        Assert.IsType<NotFoundResult>(controller.RedirectToOriginalUrl("   "));
        Assert.IsType<NotFoundResult>(controller.RedirectToOriginalUrl(string.Empty));
    }

    [Fact]
    public void RedirectToOriginalUrl_RejectsStoredUnsafeScheme() {
        using var db = CreateDbContext();
        db.Urls.Add(new UrlManager { Url = "javascript:alert(1)", ShortUrl = "Unsafe01" });
        db.SaveChanges();

        var controller = CreateController(db);
        Assert.IsType<NotFoundResult>(controller.RedirectToOriginalUrl("Unsafe01"));
    }

    [Fact]
    public void HttpStatus_ReturnsNotFoundViewFor404() {
        using var db = CreateDbContext();
        var controller = CreateController(db);

        var result = controller.HttpStatus(StatusCodes.Status404NotFound);
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("NotFound", view.ViewName);
        Assert.Equal(StatusCodes.Status404NotFound, controller.Response.StatusCode);
    }
}
