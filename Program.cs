using Microsoft.EntityFrameworkCore;
var b = WebApplication.CreateBuilder(args);
var connection = b.Configuration.GetConnectionString("Inventory") ?? throw new Exception("Set ConnectionStrings__Inventory");
b.Services.AddDbContext<InventoryDb>(o => o.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 0))));
var app = b.Build();
using (var scope = app.Services.CreateScope()) scope.ServiceProvider.GetRequiredService<InventoryDb>().Database.EnsureCreated();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/items", (InventoryDb db) => db.Items.OrderBy(x => x.Name).ToListAsync());
app.MapPost("/items", async (Input input, InventoryDb db) =>
{
    if (!input.Valid) return Results.BadRequest();
    var item = new Item { Name = input.Name.Trim(), Quantity = input.Quantity };
    db.Add(item); await db.SaveChangesAsync(); return Results.Ok(item);
});
app.MapPut("/items/{id:int}", async (int id, Input input, InventoryDb db) =>
{
    if (!input.Valid) return Results.BadRequest();
    var item = await db.Items.FindAsync(id);
    if (item == null) return Results.NotFound();
    item.Name = input.Name.Trim(); item.Quantity = input.Quantity;
    await db.SaveChangesAsync(); return Results.Ok(item);
});
app.MapDelete("/items/{id:int}", async (int id, InventoryDb db) => await db.Items.Where(x => x.Id == id).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent());
app.Run();
record Input(string Name, int Quantity) { public bool Valid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 120 && Quantity >= 0; }
class Item { public int Id { get; set; } public string Name { get; set; } = ""; public int Quantity { get; set; } }
class InventoryDb(DbContextOptions<InventoryDb> options) : DbContext(options) { public DbSet<Item> Items => Set<Item>(); }
