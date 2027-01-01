using KnockTrail.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace KnockTrail.Api;

public static class StatusEndpoint
{
    public static void MapStatusEndpoint(this WebApplication app) =>
        app.MapGet("/api/status", GetStatus);

    // ASP.NET Core supplies all three parameters. "cancel" fires if the browser goes away.
    private static async Task<Results<Ok<DatabaseStatus>, ProblemHttpResult>> GetStatus(
        DatabaseStatusReader reader,
        ILogger<DatabaseStatusReader> logger,
        CancellationToken cancel)
    {
        try
        {
            return TypedResults.Ok(await reader.ReadAsync(cancel));
        }
        catch (DatabaseUnavailableException error)
        {
            // The full error goes to our log. The browser gets only a plain message.
            logger.LogError(error, "Could not read the database status");
            return TypedResults.Problem(
                title: "The database is not available",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
