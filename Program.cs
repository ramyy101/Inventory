using Microsoft.EntityFrameworkCore;
var b = WebApplication.CreateBuilder(args);
var connection = b.Configuration.GetConnectionString("Inventory") ?? throw new Exception("Set ConnectionStrings__Inventory");
b.Services.AddDbContext<InventoryDb>(o => o.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 0))));
var app = b.Build();
using (var scope = app.Services.CreateScope()) scope.ServiceProvider.GetRequiredService<InventoryDb>().Database.EnsureCreated();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/items", (InventoryDb db) => db.Items.OrderBy(x => x.Name).ToListAsync());
app.MapGet("/movements", (InventoryDb db) => db.Movements.OrderByDescending(x=>x.Id).Take(200).ToListAsync());
app.MapPost("/items", async (Input input, InventoryDb db) => {
    if(!input.Valid) return Results.BadRequest();
    var item=new Item();
    input.Update(item);
    db.Add(item);
    db.Add(new Movement(item,item.Quantity,"Opening balance"));
    return await Save(db,item);
});
app.MapPut("/items/{id:int}", async (int id, Input input, InventoryDb db) => {
    if(!input.Valid) return Results.BadRequest();
    var item=await db.Items.FindAsync(id);
    if(item==null) return Results.NotFound();
    if(input.Version!=null && input.Version!=item.Version) return Results.Conflict();
    int old=item.Quantity;
    input.Update(item);
    if(old!=item.Quantity) db.Add(new Movement(item,item.Quantity-old,"Stock count adjustment"));
    return await Save(db,item);
});
app.MapPost("/items/{id:int}/move", async (int id, Transfer t, InventoryDb db)=>{
    var item=await db.Items.FindAsync(id);
    if(item==null) return Results.NotFound();
    if(t.Delta==0 || (long)item.Quantity+t.Delta is <0 or >1000000 || string.IsNullOrWhiteSpace(t.Reason) || t.Reason.Length>120) return Results.BadRequest();
    item.Quantity+=t.Delta;
    item.Version++;
    db.Add(new Movement(item,t.Delta,t.Reason.Trim()));
    return await Save(db,item);
});
app.MapDelete("/items/{id:int}", async (int id, InventoryDb db)=>{
    var item=await db.Items.FindAsync(id);
    if(item==null) return Results.NotFound();
    db.Remove(item);
    int old=item.Quantity;
    item.Quantity=0;
    db.Add(new Movement(item,-old,"Item removed"));
    return await Save(db,null);
});
app.Run();
static async Task<IResult> Save(InventoryDb db, Item? item){
    try { await db.SaveChangesAsync(); return item==null?Results.NoContent():Results.Ok(item); }
    catch(DbUpdateConcurrencyException){return Results.Conflict();}
    catch(DbUpdateException e) when (e.InnerException is MySqlConnector.MySqlException {Number:1062}){return Results.Conflict();}
}
record Transfer(int Delta,string Reason);
record Input(string Name,int Quantity,string? Sku=null,int? ReorderPoint=null,int? CostCents=null,int? Version=null){
    public bool Valid=>!string.IsNullOrWhiteSpace(Name)&&Name.Length<=120&&Quantity is >=0 and <=1000000 &&
        (Sku==null || System.Text.RegularExpressions.Regex.IsMatch(Sku,@"\A[A-Za-z0-9_-]{1,32}\z")) &&
        ReorderPoint is not (<0 or >1000000) && CostCents is not (<0 or >100000000);
    public void Update(Item i){
        i.Name=Name.Trim();i.Quantity=Quantity;i.Sku=Sku?.ToUpperInvariant()??i.Sku;
        i.ReorderPoint=ReorderPoint??i.ReorderPoint;i.CostCents=CostCents??i.CostCents;i.Version++;
    }
}
class Item {
    public int Id{get;set;}
    public int Version{get;set;}
    public string Name{get;set;}="";
    public string Sku{get;set;}=Guid.NewGuid().ToString("N");
    public int Quantity{get;set;}
    public int ReorderPoint{get;set;}
    public int CostCents{get;set;}
}
class Movement {
    public Movement(){}
    public Movement(Item i,int delta,string reason){Sku=i.Sku;Name=i.Name;Delta=delta;Balance=i.Quantity;Reason=reason;}
    public int Id{get;set;}
    public string Sku{get;set;}="";
    public string Name{get;set;}="";
    public int Delta{get;set;}
    public int Balance{get;set;}
    public string Reason{get;set;}="";
    public DateTime CreatedAt{get;set;}=DateTime.UtcNow;
}
class InventoryDb(DbContextOptions<InventoryDb> options):DbContext(options){
    public DbSet<Item> Items=>Set<Item>();
    public DbSet<Movement> Movements=>Set<Movement>();
    protected override void OnModelCreating(ModelBuilder m){
        m.Entity<Item>().Property(i=>i.Version).IsConcurrencyToken();
        m.Entity<Item>().Property(i=>i.Sku).HasMaxLength(32);
        m.Entity<Item>().HasIndex(i=>i.Sku).IsUnique();
    }
}
