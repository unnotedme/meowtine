using System.Data.Common;
using System.Security.Claims;
using System.Text.Json;
using Meowtine.Core;
using Microsoft.EntityFrameworkCore;

namespace Meowtine.Api;

// Backup: the device sends its save, and gets the combined one back.
public static class SaveEndpoints
{
    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true };

    public static void MapSave(this WebApplication app)
    {
        app.MapPost("/api/save", async (SaveFile incoming, ClaimsPrincipal who, SaveRepository saves) =>
        {
            try
            {
                return Results.Ok(await saves.MergeAsync(IdOf(who), incoming));
            }
            catch (Exception e) when (e is InvalidOperationException || BrokeARule(e))
            {
                return Results.BadRequest(); // a rule in the database said this save makes no sense
            }
        }).RequireAuthorization();

        // "Download my data" on the Account screen.
        app.MapGet("/api/save", async (ClaimsPrincipal who, SaveRepository saves) =>
        {
            var save = await saves.LoadAsync(IdOf(who)) ?? new SaveFile();
            return Results.File(JsonSerializer.SerializeToUtf8Bytes(save, Readable), "application/json", "meowtine-data.json");
        }).RequireAuthorization();
    }

    // Database error codes that start with 2 are about the data, not about the database being down.
    // Some rules are only checked at the very end, and those errors arrive without the wrapper.
    private static bool BrokeARule(Exception e) =>
        (e as DbException ?? e.InnerException as DbException)?.SqlState?.StartsWith('2') == true;

    public static Guid IdOf(ClaimsPrincipal who) => Guid.Parse(who.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
