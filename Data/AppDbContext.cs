using Microsoft.EntityFrameworkCore;
using ShortUrlTask.Models;
using System.Collections.Generic;



namespace ShortUrlTask.Data {
    public class AppDbContext : DbContext
    {
        public DbSet<ShortUrl> ShortUrls => Set<ShortUrl>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    }
}
