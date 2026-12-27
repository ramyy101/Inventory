using Microsoft.EntityFrameworkCore;

class Item
{
    public int Id { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = "";
    public string Sku { get; set; } = Guid.NewGuid().ToString("N");
    public int Quantity { get; set; }
    public int ReorderPoint { get; set; }
    public int CostCents { get; set; }
}

class Movement
{
    public Movement()
    {
    }

    public Movement(Item i, int delta, string reason)
    {
        Sku = i.Sku;
        Name = i.Name;
        Delta = delta;
        Balance = i.Quantity;
        Reason = reason;
    }

    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public int Delta { get; set; }
    public int Balance { get; set; }
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

class InventoryDb(DbContextOptions<InventoryDb> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Movement> Movements => Set<Movement>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Item>().Property(i => i.Version).IsConcurrencyToken();
        m.Entity<Item>().Property(i => i.Sku).HasMaxLength(32);
        m.Entity<Item>().HasIndex(i => i.Sku).IsUnique();
    }
}
