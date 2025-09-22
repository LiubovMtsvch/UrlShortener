using System;
using ShortUrlTask.Models;
using Microsoft.EntityFrameworkCore;
using ShortUrlTask.Data;
using ShortUrlTask.Services;
using ShortUrlTask.Dto;
using ShortUrlTask.Utils;

var builder = WebApplication.CreateBuilder(args);

// Регистрация сервисов с Scoped временем жизни для обеспечения изоляции между запросами
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ShortUrlService>();
builder.Services.AddScoped<ShortUrlGenerator>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    ));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Применение миграций при запуске для обновления схемы без ручного вмешательства
    db.Database.Migrate(); 
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");



app.MapGet("/{code}", async (string code, ShortUrlService service) =>
{
    if (string.IsNullOrWhiteSpace(code))
        return Results.NotFound("Код не указан");

    var link = await service.GetByCodeAsync(code);
    if (link == null)
        return Results.NotFound("Ссылка не найдена");
   
    link.ClickCount++;
    await service.SaveAsync();

    return Results.Redirect(link.OriginalUrl);
});

app.MapPost("/shorturl", async (UrlDto urlDto, AppDbContext db) =>
{
    if (!Uri.TryCreate(urlDto.Url, UriKind.Absolute, out var inputUrl))
        return Results.BadRequest("Invalid URL");

    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    var random = new Random();
    // Генерация короткого уникального кода для ссылки 
    var shortCode = new string(Enumerable.Range(0, 8)
        .Select(_ => chars[random.Next(chars.Length)]).ToArray());

    var shortUrl = new ShortUrl
    {
        OriginalUrl = inputUrl.ToString(),
        ShortCode = shortCode,
        CreatedAt = DateTime.UtcNow
    };

    db.ShortUrls.Add(shortUrl);
    await db.SaveChangesAsync();

    return Results.Ok(new { shortUrl.Id, shortUrl.ShortCode });
});

app.Run();
