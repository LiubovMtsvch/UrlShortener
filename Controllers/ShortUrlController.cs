using Microsoft.AspNetCore.Mvc;
using ShortUrlTask.Models;
using ShortUrlTask.Services;

namespace ShortUrlTask.Controllers
{
    public class ShortUrlController : Controller
    {
        private readonly ShortUrlService _service;

        public ShortUrlController(ShortUrlService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Redirect(string code)
        {
            // Если код для ссылки не передан, тогда невозможно найти ссылку - сразу возвращаем ошибку

            if (string.IsNullOrWhiteSpace(code))
                return NotFound("Не найдено");

            var link = await _service.GetByCodeAsync(code);
            if (link == null)
                return NotFound("Ссылка не найдена");

            link.ClickCount++;
            await _service.SaveAsync();

            return base.Redirect(Uri.EscapeUriString(link.OriginalUrl));


        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create(ShortUrl model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Валидация URL на корректность и существование — защита от фейковых или опечатанных ссылок
            var (isValid, error) = _service.ValidateUrl(model.OriginalUrl);
            if (!isValid)
            {
                // Добавление ошибки в ModelState — отображение сообщения пользователю рядом с полем
                ModelState.AddModelError(nameof(model.OriginalUrl), error!);
                return View(model);
            }

            await _service.TryCreateAsync(model);
            // Создание новой короткой ссылки — генерация кода и сохранение в базу
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Edit([FromQuery] List<int> ids)
        {
            var links = await _service.GetByIdsAsync(ids);
            if (!links.Any())
                return NotFound();

            return View(links);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(List<ShortUrl> links)
        {
            var (success, errors) = await _service.TryUpdateAsync(links);

            if (!success)
            {

                // Привязка ошибок к конкретным полям — отображение сообщений рядом с соответствующими URL
                for (int i = 0; i < links.Count; i++)
                {
                    var link = links[i];
                    if (errors.TryGetValue(link.Id, out var errorMessage))
                    {
                        ModelState.AddModelError($"[{i}].OriginalUrl", errorMessage);
                    }
                }

                return View(links);
            }

            return RedirectToAction("Index", "Home");
        }


        [HttpPost]
        public async Task<IActionResult> DeleteConfirmed(List<int> ids)
        {
            await _service.DeleteAsync(ids);

            return RedirectToAction("Index", "Home");
        }
    }
}
