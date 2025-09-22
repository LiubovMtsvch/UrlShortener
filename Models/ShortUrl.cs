using System.ComponentModel.DataAnnotations;

namespace ShortUrlTask.Models
{
    public class ShortUrl
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите URL")]
        [Url(ErrorMessage = "Неверный формат URL")]
        [StringLength(2048, ErrorMessage = "URL слишком длинный (максимум 2048 символов)")]
        public string OriginalUrl { get; set; } = string.Empty;
        public string ShortCode { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int ClickCount { get; set; } = 0;
    }

}
