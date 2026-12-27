using Microsoft.EntityFrameworkCore;

var b = WebApplication.CreateBuilder(args);
var connection = b.Configuration.GetConnectionString("Inventory") ?? throw new Exception("Set ConnectionStrings__Inventory");
b.Services.AddDbContext<InventoryDb>(o => o.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 0))));
b.AddOperatorAccess();
b.Services.AddProblemDetails();
var app = b.Build();
app.UseExceptionHandler();
app.UseOperatorAccess();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<InventoryDb>().Database.EnsureCreated();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGroup("").RequireAuthorization().MapStock();
app.Run();
