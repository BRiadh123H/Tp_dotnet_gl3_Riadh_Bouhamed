using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using TP3.Data;
using TP3.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.MigrationsHistoryTable("__RentalMigrationsHistory")));
builder.Services.AddSingleton<IMongoClient>(_ =>
{
    var connectionString = builder.Configuration["MongoDb:ConnectionString"]
        ?? throw new InvalidOperationException("La chaîne MongoDb:ConnectionString n'est pas configurée.");
    var settings = MongoClientSettings.FromConnectionString(connectionString);
    settings.ServerSelectionTimeout = TimeSpan.FromSeconds(1);
    return new MongoClient(settings);
});
builder.Services.AddSingleton(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var databaseName = configuration["MongoDb:Database"]
        ?? throw new InvalidOperationException("La base MongoDb:Database n'est pas configurée.");
    return serviceProvider.GetRequiredService<IMongoClient>().GetDatabase(databaseName);
});
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}");

app.Run();


