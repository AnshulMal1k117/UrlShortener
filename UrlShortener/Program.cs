using Microsoft.EntityFrameworkCore;
using UrlShortener.Data;

namespace UrlShortener {
    public class Program {
        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var mvcBuilder = builder.Services.AddControllersWithViews();
            if (builder.Environment.IsDevelopment()) {
                mvcBuilder.AddRazorRuntimeCompilation();
            }
            builder.Services.AddDbContext<ApplicationDbContext>(optionsAction: options => options.UseSqlServer(
                builder.Configuration.GetConnectionString(name: "DefaultConnection")
            ));

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment()) {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.Use(async (context, next) => {
                context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
                context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
                context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
                await next();
            });

            app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

            app.MapControllerRoute(
                name: "ShortUrl",
                pattern: "SUrl/{shortUrl}",
                defaults: new { controller = "Home", action = "RedirectToOriginalUrl" }
            );
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}"
            );

            app.Run();
        }
    }
}
