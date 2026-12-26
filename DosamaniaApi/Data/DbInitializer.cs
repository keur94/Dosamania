using DosamaniaApi.Models;

namespace DosamaniaApi.Data;

public static class DbInitializer
{
    public static void SeedSuperAdmin(DosamaniaDbContext db)
    {
        var superAdmin = db.Users.FirstOrDefault(u => u.Username == "Krips@Dosamania");
        if (superAdmin == null)
        {
            db.Users.Add(new User
            {
                Username = "Krips@Dosamania",
                Password = "9925133638",
                Role = "SuperAdmin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            db.SaveChanges();
        }
        else if (string.IsNullOrEmpty(superAdmin.Password))
        {
            superAdmin.Password = "9925133638";
            db.SaveChanges();
        }
    }
}
