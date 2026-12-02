using Artemis.Infrastructure.Extensions;
using Artemis.Infrastructure.Seeders;
using Microsoft.AspNetCore.Mvc;

namespace Artemis.WebApp;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddWebAuthentication();
        builder.Services.AddScoped<DevelopmentIdentitySeeder>();
        builder.Services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddHealthChecks();

        var app = builder.Build();
        if (args.Contains("--seed-identity"))
        {
            await using var scope = app.Services.CreateAsyncScope();
            var password = app.Configuration["DevelopmentSeed:Password"]
                ?? throw new InvalidOperationException(
                    "Configure DevelopmentSeed:Password using local user secrets.");
            await scope.ServiceProvider.GetRequiredService<DevelopmentIdentitySeeder>()
                .SeedAsync(password);
            Console.WriteLine("Demo accounts prepared: admin, cajero, cliente, admin-api, comercio.");
            return;
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks("/health").AllowAnonymous();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");
        app.Run();
    }
}
