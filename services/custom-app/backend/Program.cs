using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Db>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
var app = builder.Build();

// Create the tables; retry while the database is still starting
for (var attempt = 1;; attempt++)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<Db>().Database;
        database.EnsureCreated();
        // Older tables have no owner column yet
        database.ExecuteSqlRaw(
            """ALTER TABLE "Subscriptions" ADD COLUMN IF NOT EXISTS "Owner" text NOT NULL DEFAULT ''""");
        break;
    }
    catch (Exception) when (attempt < 10)
    {
        Thread.Sleep(3000);
    }
}

app.MapGet("/health", async (Db db) =>
    await db.Database.CanConnectAsync() ? Results.Ok("ok") : Results.StatusCode(503));

var api = app.MapGroup("/api/subscriptions");

// Authelia sends the logged in user in the Remote-User header (through Caddy and Nginx)
api.AddEndpointFilter(async (context, next) =>
    string.IsNullOrEmpty(User(context.HttpContext.Request))
        ? Results.Unauthorized()
        : await next(context));

static string User(HttpRequest request) => request.Headers["Remote-User"].ToString();

api.MapGet("/", (HttpRequest request, Db db) =>
{
    var user = User(request);
    return db.Subscriptions.Where(s => s.Owner == user).OrderBy(s => s.Name).ToListAsync();
});
api.MapGet("/summary", async (HttpRequest request, Db db) =>
{
    var user = User(request);
    var active = await db.Subscriptions.Where(s => s.Owner == user && s.Active).ToListAsync();
    var monthly = active.Sum(s => s.Monthly);
    return new
    {
        User = user,
        Monthly = Math.Round(monthly, 2),
        Yearly = Math.Round(monthly * 12, 2),
        Count = active.Count,
        Categories = active.GroupBy(s => s.Category)
            .Select(g => new { Name = g.Key, Monthly = Math.Round(g.Sum(s => s.Monthly), 2) })
            .OrderByDescending(c => c.Monthly)
    };
});

api.MapPost("/", async (Input input, HttpRequest request, Db db) =>
{
    if (input.Error() is { } error) return Results.BadRequest(error);
    var sub = new Subscription { Owner = User(request) };
    input.CopyTo(sub);
    db.Add(sub);
    await db.SaveChangesAsync();
    return Results.Created($"/api/subscriptions/{sub.Id}", sub);
});

api.MapPut("/{id:int}", async (int id, Input input, HttpRequest request, Db db) =>
{
    if (input.Error() is { } error) return Results.BadRequest(error);
    var user = User(request);
    var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id && s.Owner == user);
    if (sub is null) return Results.NotFound();
    input.CopyTo(sub);
    await db.SaveChangesAsync();
    return Results.Ok(sub);
});

api.MapDelete("/{id:int}", async (int id, HttpRequest request, Db db) =>
{
    var user = User(request);
    var deleted = await db.Subscriptions.Where(s => s.Id == id && s.Owner == user).ExecuteDeleteAsync();
    return deleted > 0 ? Results.NoContent() : Results.NotFound();
});

app.Run();

record Input(string? Name, string? Category, decimal Price, bool Yearly, bool Active)
{
    public string? Error() =>
        string.IsNullOrWhiteSpace(Name) || Name.Length > 100 ? "Name is required (max 100 characters)."
        : Category?.Length > 50 ? "Category is too long (max 50 characters)."
        : Price < 0 || Price > 100000 ? "Price must be between 0 and 100000."
        : null;

    public void CopyTo(Subscription s)
    {
        s.Name = Name!.Trim();
        s.Category = string.IsNullOrWhiteSpace(Category) ? "Other" : Category.Trim();
        s.Price = Price;
        s.Yearly = Yearly;
        s.Active = Active;
    }
}

class Subscription
{
    public int Id { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Owner { get; set; } = "";

    public string Name { get; set; } = "";
    public string Category { get; set; } = "Other";
    public decimal Price { get; set; }
    public bool Yearly { get; set; }
    public bool Active { get; set; }
    public decimal Monthly => Yearly ? Price / 12 : Price;
}

class Db(DbContextOptions<Db> options) : DbContext(options)
{
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
}