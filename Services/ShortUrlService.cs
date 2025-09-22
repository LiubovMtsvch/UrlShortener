using Microsoft.EntityFrameworkCore;
using ShortUrlTask.Data;
using ShortUrlTask.Models;
using ShortUrlTask.Utils;

namespace ShortUrlTask.Services
{
    public class ShortUrlService
    {
        private readonly AppDbContext _context;
        private readonly ShortUrlGenerator _generator;

        public ShortUrlService(AppDbContext context, ShortUrlGenerator generator)
        {
            _context = context;
            _generator = generator;
        }

        public (bool IsValid, string? Error) ValidateUrl(string url)
        {
            // Проверка, что URL начинается с http/https — иначе пользователь может ввести произвольную строку, которой просто не существует 
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return (false, "Введите корректный URL, начинающийся с http или https");
            }

            try
            {
                // Проверка DNS, чтобы убедиться, что домен реально существует (чтобы не сохранять в БД несуществующие ссылки)
                var host = uri.Host;
                var entry = System.Net.Dns.GetHostEntry(host);
                if (entry.AddressList.Length == 0)
                    return (false, "Домен не существует или не отвечает");
            }
            catch
            {
                // На случай, если DNS-запрос вообще не удался (ошибка сети, днс-сервер не отвечает и др. причины)
                return (false, "Домен не существует или не отвечает");
            }

            return (true, null);
        }


        public async Task<(bool Success, string? Error)> TryCreateAsync(ShortUrl model)
        {
            var validation = ValidateUrl(model.OriginalUrl);
            if (!validation.IsValid)
                return (false, validation.Error);

            // Использование генерации короткого кода
            model.ShortCode = await _generator.GenerateUniqueAsync();
            model.CreatedAt = DateTime.UtcNow;
            model.ClickCount = 0;

            _context.ShortUrls.Add(model);
            await _context.SaveChangesAsync();

            return (true, null);
        }


        public async Task<(bool Success, Dictionary<int, string>)> TryUpdateAsync(List<ShortUrl> links)
        {
            var errors = new Dictionary<int, string>();

            var ids = links.Select(l => l.Id).ToList();

            // Загрузка ссылок одним запросом (снижает количество round-trips)
            var existingLinks = await _context.ShortUrls
                .Where(l => ids.Contains(l.Id))
                .ToListAsync();

            foreach (var item in links)
            {
                var validation = ValidateUrl(item.OriginalUrl);
                if (!validation.IsValid)
                {
                    errors[item.Id] = validation.Error!;
                    continue;
                }

                var existing = existingLinks.FirstOrDefault(l => l.Id == item.Id);
                if (existing != null)
                {
                    // Обновляем только оригинальный URL, остальные поля остаются
                    existing.OriginalUrl = item.OriginalUrl;
                }
            }

            await _context.SaveChangesAsync();
            return (errors.Count == 0, errors);
        }


        public async Task<ShortUrl?> GetByCodeAsync(string code)
        {
            return await _context.ShortUrls.FirstOrDefaultAsync(l => l.ShortCode == code);
        }

        public async Task SaveAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<List<ShortUrl>> GetByIdsAsync(List<int> ids)
        {
            return await _context.ShortUrls
                .Where(l => ids.Contains(l.Id))
                .ToListAsync();
        }

        public async Task<ShortUrl?> GetByIdAsync(int id)
        {
            return await _context.ShortUrls.FindAsync(id);
        }

        public async Task DeleteAsync(List<int> ids)
        {
            var links = await GetByIdsAsync(ids);

            // Удаление ссылки полностью, потому что нет смысла хранить удаленные ссылки
            _context.ShortUrls.RemoveRange(links);
            await _context.SaveChangesAsync();
        }
    }
}
