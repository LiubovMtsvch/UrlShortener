using ShortUrlTask.Data;
using Microsoft.EntityFrameworkCore;

namespace ShortUrlTask.Utils
{
    public class ShortUrlGenerator
    {
        private readonly AppDbContext _context;

        // Используем ограниченный набор символов, чтобы короткие коды были легко читаемы и не содержали спецсимволов
        private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        // Используем обычный Random, так как ссылки не используются для авторизации  (криптографическая стойкость не важна)
        private readonly Random _random = new();
        public ShortUrlGenerator(AppDbContext context)
        {
            _context = context;
        }

        public async Task<string> GenerateUniqueAsync(int length = 8)
        {
            string code;

            do
            {
                // Генерация случайного кода для ссылки заданной длины (основа короткой ссылки)
                code = new string(Enumerable.Range(0, length)
                    .Select(_ => Chars[_random.Next(Chars.Length)]).ToArray());

                // Проверка уникальности кода в базе (чтобы избежать коллизий при генерации)
                
            }
            while (await _context.ShortUrls.AnyAsync(l => l.ShortCode == code));

            return code;
        }
    }


}
