using Microsoft.EntityFrameworkCore;

internal static class StockEndpoints
{
    public static void MapStock(this RouteGroupBuilder app)
    {
        app.MapGet("/items", (InventoryDb db) => db.Items.OrderBy(x => x.Name).ToListAsync());
        app.MapGet("/movements", (InventoryDb db) => db.Movements.OrderByDescending(x => x.Id).Take(200).ToListAsync());
        app.MapPost("/items", async (Input input, InventoryDb db) =>
        {
            if (!input.Valid)
                return Results.BadRequest();
            var item = new Item();
            input.Update(item);
            db.Add(item);
            db.Add(new Movement(item, item.Quantity, "Opening balance"));
            return await Save(db, item);
        });
        app.MapPut("/items/{id:int}", async (int id, Input input, InventoryDb db) =>
        {
            if (!input.Valid)
                return Results.BadRequest();
            var item = await db.Items.FindAsync(id);
            if (item == null)
                return Results.NotFound();
            if (input.Version == null)
                return Results.BadRequest();
            if (input.Version != item.Version)
                return Results.Conflict();
            int old = item.Quantity;
            input.Update(item);
            if (old != item.Quantity)
                db.Add(new Movement(item, item.Quantity - old, "Stock count adjustment"));
            return await Save(db, item);
        });
        app.MapPost("/items/{id:int}/move", async (int id, Transfer t, InventoryDb db) =>
        {
            var item = await db.Items.FindAsync(id);
            if (item == null)
                return Results.NotFound();
            if (t.Delta == 0 || (long)item.Quantity + t.Delta is < 0 or > 1000000 || string.IsNullOrWhiteSpace(t.Reason) || t.Reason.Length > 120)
                return Results.BadRequest();
            item.Quantity += t.Delta;
            item.Version++;
            db.Add(new Movement(item, t.Delta, t.Reason.Trim()));
            return await Save(db, item);
        });
        app.MapDelete("/items/{id:int}", async (int id, InventoryDb db) =>
        {
            var item = await db.Items.FindAsync(id);
            if (item == null)
                return Results.NotFound();
            db.Remove(item);
            int old = item.Quantity;
            item.Quantity = 0;
            db.Add(new Movement(item, -old, "Item removed"));
            return await Save(db, null);
        });
    }

    static async Task<IResult> Save(InventoryDb db, Item? item)
    {
        try
        {
            await db.SaveChangesAsync();
            return item == null ? Results.NoContent() : Results.Ok(item);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
        catch (DbUpdateException e)when (e.InnerException is MySqlConnector.MySqlException { Number: 1062 })
        {
            return Results.Conflict();
        }
    }
}
