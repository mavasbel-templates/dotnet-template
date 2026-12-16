using Microsoft.Extensions.Logging;
using Serilog;

namespace Infrastructure;

// Serilog wiring for the catalog. Console sink only: no file sink, no
// external collector, nothing to clean up. The composition root calls
// AddCatalogLogging once; tests never configure logging.
public static class CatalogLogging
{
    public static ILoggingBuilder AddCatalogLogging(this ILoggingBuilder logging)
    {
        var logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();
        logging.ClearProviders();
        logging.AddSerilog(logger);
        return logging;
    }
}
