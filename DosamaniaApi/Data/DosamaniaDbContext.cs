using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Models;

namespace DosamaniaApi.Data;

public class DosamaniaDbContext : DbContext
{
    public DosamaniaDbContext(DbContextOptions<DosamaniaDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<DiningTable> DiningTables => Set<DiningTable>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UpiQrCode> UpiQrCodes => Set<UpiQrCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- Relationships ---

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.DiningTable)
            .WithMany(t => t.Orders)
            .HasForeignKey(o => o.DiningTableId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Order)
            .WithMany(o => o.OrderItems)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Product)
            .WithMany()
            .HasForeignKey(oi => oi.ProductId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .Property(oi => oi.CustomName)
            .HasMaxLength(200);

        modelBuilder.Entity<Bill>()
            .HasOne(b => b.Order)
            .WithOne(o => o.Bill)
            .HasForeignKey<Bill>(b => b.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Bill>()
            .HasOne(b => b.DiningTable)
            .WithMany()
            .HasForeignKey(b => b.DiningTableId)
            .OnDelete(DeleteBehavior.SetNull);

        // --- Precision ---
        modelBuilder.Entity<Product>().Property(p => p.Price).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<OrderItem>().Property(oi => oi.UnitPrice).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Bill>().Property(b => b.Subtotal).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Bill>().Property(b => b.Tax).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Bill>().Property(b => b.TotalAmount).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Bill>().Property(b => b.AmountReceived).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Expense>().Property(e => e.Amount).HasColumnType("decimal(10,2)");

        // --- Indexes ---
        modelBuilder.Entity<Order>().HasIndex(o => o.Status);
        modelBuilder.Entity<Order>().HasIndex(o => o.CreatedAt);
        modelBuilder.Entity<Bill>().HasIndex(b => b.CreatedAt);
        modelBuilder.Entity<Bill>().HasIndex(b => b.IsPaid);
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<UpiQrCode>().Property(q => q.Name).HasMaxLength(120);
        modelBuilder.Entity<UpiQrCode>().HasIndex(q => q.IsSelected);
        modelBuilder.Entity<UpiQrCode>().HasIndex(q => q.IsActive);

        // --- Seed Data ---
        SeedCategories(modelBuilder);
        SeedDiningTables(modelBuilder);
        SeedProducts(modelBuilder);
        SeedUsers(modelBuilder);
    }

    private static void SeedCategories(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "SPECIAL ITEMS", SortOrder = 1 },
            new Category { Id = 2, Name = "FANCY DOSA", SortOrder = 2 },
            new Category { Id = 3, Name = "MASALA DOSA", SortOrder = 3 },
            new Category { Id = 4, Name = "PAPER DOSA", SortOrder = 4 },
            new Category { Id = 5, Name = "PAV BHAJI", SortOrder = 5 },
            new Category { Id = 6, Name = "SOUP", SortOrder = 6 },
            new Category { Id = 7, Name = "RICE", SortOrder = 7 },
            new Category { Id = 8, Name = "SURTI MYSORE", SortOrder = 8 },
            new Category { Id = 9, Name = "CHINESE", SortOrder = 9 },
            new Category { Id = 10, Name = "COLD DRINKS", SortOrder = 10 },
            new Category { Id = 11, Name = "SALAD & PAPAD", SortOrder = 11 }
        );
    }

    private static void SeedDiningTables(ModelBuilder modelBuilder)
    {
        var tables = new List<DiningTable>();
        for (int i = 1; i <= 14; i++)
        {
            tables.Add(new DiningTable
            {
                Id = i,
                Name = $"Table {i:D2}",
                Status = "Free"
            });
        }
        modelBuilder.Entity<DiningTable>().HasData(tables);
    }

    private static void SeedProducts(ModelBuilder modelBuilder)
    {
        int id = 1;
        var products = new List<Product>();

        // SPECIAL ITEMS (CategoryId = 1)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "PATIYALA MYSORE", Price = 250, CategoryId = 1 },
            new Product { Id = id++, Name = "HUNGAMA", Price = 250, CategoryId = 1 },
            new Product { Id = id++, Name = "RAJWADI MYSORE", Price = 280, CategoryId = 1 },
            new Product { Id = id++, Name = "KAJU MYSORE", Price = 280, CategoryId = 1 },
            new Product { Id = id++, Name = "2-20 DOSA", Price = 280, CategoryId = 1 },
            new Product { Id = id++, Name = "MATKA DOSA", Price = 300, CategoryId = 1 },
            new Product { Id = id++, Name = "DOSAMANIA SPECIAL", Price = 350, CategoryId = 1 },
        });

        // FANCY DOSA (CategoryId = 2)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "PALAK PANEER DOSA", Price = 160, CategoryId = 2 },
            new Product { Id = id++, Name = "CHIENESE DOSA", Price = 170, CategoryId = 2 },
            new Product { Id = id++, Name = "MAGGIE DOSA", Price = 170, CategoryId = 2 },
            new Product { Id = id++, Name = "JINI ROLL", Price = 180, CategoryId = 2 },
            new Product { Id = id++, Name = "DILKHUSH DOSA", Price = 190, CategoryId = 2 },
            new Product { Id = id++, Name = "SPRING ROLL DOSA", Price = 190, CategoryId = 2 },
            new Product { Id = id++, Name = "RAJA RANI DOSA", Price = 200, CategoryId = 2 },
            new Product { Id = id++, Name = "CHIPS DOSA", Price = 200, CategoryId = 2 },
            new Product { Id = id++, Name = "KURKURE DOSA", Price = 200, CategoryId = 2 },
            new Product { Id = id++, Name = "SP. CHEESE DABELI DOSA", Price = 200, CategoryId = 2 },
            new Product { Id = id++, Name = "PIZZA DOSA", Price = 220, CategoryId = 2 },
            new Product { Id = id++, Name = "BURJ KHALIFA DOSA", Price = 220, CategoryId = 2 },
            new Product { Id = id++, Name = "JETHALAL DOSA", Price = 220, CategoryId = 2 },
            new Product { Id = id++, Name = "RAJWADI DOSA", Price = 220, CategoryId = 2 },
            new Product { Id = id++, Name = "CHEESE PANEER CHILLI DOSA", Price = 230, CategoryId = 2 },
        });

        // MASALA DOSA (CategoryId = 3)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "MASALA PAPER", Price = 90, CategoryId = 3 },
            new Product { Id = id++, Name = "MASALA DOSA", Price = 110, CategoryId = 3 },
            new Product { Id = id++, Name = "GARLIC MASALA DOSA", Price = 120, CategoryId = 3 },
            new Product { Id = id++, Name = "GREEN DOSA", Price = 130, CategoryId = 3 },
            new Product { Id = id++, Name = "SWEETCORN DOSA", Price = 130, CategoryId = 3 },
            new Product { Id = id++, Name = "PANEER MASALA DOSA", Price = 140, CategoryId = 3 },
            new Product { Id = id++, Name = "CHEESE MASALA DOSA", Price = 140, CategoryId = 3 },
            new Product { Id = id++, Name = "SWEETCORN CHEESE MASALA DOSA", Price = 150, CategoryId = 3 },
            new Product { Id = id++, Name = "PANEER CHEESE MASALA DOSA", Price = 150, CategoryId = 3 },
        });

        // PAPER DOSA (CategoryId = 4)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "SADA PAPER", Price = 50, CategoryId = 4 },
            new Product { Id = id++, Name = "NYLOAN PAPER", Price = 60, CategoryId = 4 },
            new Product { Id = id++, Name = "BABY PAPER", Price = 60, CategoryId = 4 },
            new Product { Id = id++, Name = "GARLIC PAPER", Price = 80, CategoryId = 4 },
            new Product { Id = id++, Name = "PANEER PAPER", Price = 80, CategoryId = 4 },
            new Product { Id = id++, Name = "CHEESE PAPER", Price = 100, CategoryId = 4 },
            new Product { Id = id++, Name = "CHOCOLATE PAPER", Price = 100, CategoryId = 4 },
            new Product { Id = id++, Name = "LIMBUMARI PAPER", Price = 100, CategoryId = 4 },
            new Product { Id = id++, Name = "CHEESE CHOCOLATE PAPER", Price = 110, CategoryId = 4 },
            new Product { Id = id++, Name = "CHEESE GARLIC PAPER", Price = 120, CategoryId = 4 },
            new Product { Id = id++, Name = "MUKHVAS PAPER", Price = 130, CategoryId = 4 },
            new Product { Id = id++, Name = "CHATPATA PAPER", Price = 150, CategoryId = 4 },
        });

        // PAV BHAJI (CategoryId = 5)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "BUTTER PAV BHAJI", Price = 100, CategoryId = 5 },
            new Product { Id = id++, Name = "PANEER PAV BHAJI", Price = 120, CategoryId = 5 },
            new Product { Id = id++, Name = "GREEN PAV BHAJI", Price = 130, CategoryId = 5 },
            new Product { Id = id++, Name = "CHEESE PAV BHAJI", Price = 150, CategoryId = 5 },
            new Product { Id = id++, Name = "PANEER TUKDA PAV BHAJI", Price = 150, CategoryId = 5 },
            new Product { Id = id++, Name = "EXTRA PAV", Price = 10, CategoryId = 5 },
        });

        // SOUP (CategoryId = 6)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "MANCHOW SOUP", Price = 80, CategoryId = 6 },
            new Product { Id = id++, Name = "LEMON CORIANDER", Price = 80, CategoryId = 6 },
            new Product { Id = id++, Name = "HOT AND SOUR", Price = 80, CategoryId = 6 },
            new Product { Id = id++, Name = "TOMATO SOUP", Price = 80, CategoryId = 6 },
            new Product { Id = id++, Name = "NOODLE SOUP", Price = 80, CategoryId = 6 },
        });

        // RICE (CategoryId = 7)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "VEG. PULAV", Price = 140, CategoryId = 7 },
            new Product { Id = id++, Name = "KASHMIRI PULAV", Price = 160, CategoryId = 7 },
            new Product { Id = id++, Name = "VEG. BIRYANI", Price = 180, CategoryId = 7 },
        });

        // SURTI MYSORE (CategoryId = 8)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "MYSORE", Price = 130, CategoryId = 8 },
            new Product { Id = id++, Name = "GREEN MYSORE", Price = 140, CategoryId = 8 },
            new Product { Id = id++, Name = "SWEETCORN MYSORE", Price = 140, CategoryId = 8 },
            new Product { Id = id++, Name = "SCHEZWAN MYSORE", Price = 150, CategoryId = 8 },
            new Product { Id = id++, Name = "CHEESE MYSORE", Price = 150, CategoryId = 8 },
            new Product { Id = id++, Name = "SWEETCORN CHEESE MYSORE", Price = 150, CategoryId = 8 },
            new Product { Id = id++, Name = "PANEER SURMA MYSORE", Price = 160, CategoryId = 8 },
            new Product { Id = id++, Name = "PANEER TUKDA MYSORE", Price = 160, CategoryId = 8 },
            new Product { Id = id++, Name = "GOTALA", Price = 200, CategoryId = 8 },
            new Product { Id = id++, Name = "GREEN GOTALA", Price = 220, CategoryId = 8 },
        });

        // CHINESE (CategoryId = 9)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "HALF MANCHURIAN", Price = 90, CategoryId = 9 },
            new Product { Id = id++, Name = "HALF CHINESE BHEL", Price = 100, CategoryId = 9 },
            new Product { Id = id++, Name = "MANCHURIAN GRAVY / DRY", Price = 140, CategoryId = 9 },
            new Product { Id = id++, Name = "CHINESE BHEL", Price = 150, CategoryId = 9 },
            new Product { Id = id++, Name = "HAKKA NOODLES", Price = 150, CategoryId = 9 },
            new Product { Id = id++, Name = "SCHEZWAN MANCHURIAN", Price = 150, CategoryId = 9 },
            new Product { Id = id++, Name = "SCHEZWAN NOODLES", Price = 150, CategoryId = 9 },
            new Product { Id = id++, Name = "BOMBE BHEL", Price = 160, CategoryId = 9 },
            new Product { Id = id++, Name = "BOMBE CHEESE BHEL", Price = 170, CategoryId = 9 },
            new Product { Id = id++, Name = "PANEER CHILLI GRAVY", Price = 180, CategoryId = 9 },
            new Product { Id = id++, Name = "PANEER CHILLI DRY", Price = 200, CategoryId = 9 },
        });

        // COLD DRINKS (CategoryId = 10)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "BUTTERMILK", Price = 15, CategoryId = 10 },
            new Product { Id = id++, Name = "COLD DRINKS", Price = 20, CategoryId = 10 },
        });

        // SALAD & PAPAD (CategoryId = 11)
        products.AddRange(new[]
        {
            new Product { Id = id++, Name = "PAPAD", Price = 20, CategoryId = 11 },
            new Product { Id = id++, Name = "SALAD", Price = 30, CategoryId = 11 },
        });

        modelBuilder.Entity<Product>().HasData(products);
    }

    private static void SeedUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Username = "Krips@Dosamania",
                Password = "9925133638",
                Role = "SuperAdmin",
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
