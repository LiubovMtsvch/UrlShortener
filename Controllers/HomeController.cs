using Microsoft.AspNetCore.Mvc;
using ShortUrlTask.Models;
using ShortUrlTask.Data;  
using System.Linq;

namespace ShortUrlTask.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var links = _context.ShortUrls.ToList(); 
            return View(links); 
        }

    }
}
