using Artemis.Infrastructure.Extensions;

namespace Artemis.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers();
        builder.Services.AddHealthChecks();

        var app = builder.Build();
        app.MapControllers();
        app.MapHealthChecks("/health");
        app.Run();
    }
}
