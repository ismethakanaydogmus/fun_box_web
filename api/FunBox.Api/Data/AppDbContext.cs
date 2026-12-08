using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
