using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Models;

namespace ProductsApi.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Store> Stores { get; set; }
        public DbSet<OtpCode> OtpCodes { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseItem> PurchaseItems { get; set; }
        public DbSet<Expense> Expenses { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ضبط الأعمدة العشرية decimal(18,2)
            builder.Entity<Product>(entity =>
            {
                entity.Property(p => p.Price).HasColumnType("decimal(18,2)");
                entity.Property(p => p.CostPrice).HasColumnType("decimal(18,2)");

                entity.HasOne(p => p.Store)
                    .WithMany()
                    .HasForeignKey(p => p.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Category)
                    .WithMany()
                    .HasForeignKey(p => p.CategoryId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(p => new { p.StoreId, p.Barcode });
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.HasOne(u => u.Store)
                    .WithMany()
                    .HasForeignKey(u => u.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Category>(entity =>
            {
                entity.HasOne(c => c.Store)
                    .WithMany()
                    .HasForeignKey(c => c.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<OtpCode>(entity =>
            {
                entity.HasIndex(o => new { o.Email, o.Purpose, o.IsUsed });
            });

            builder.Entity<Invoice>(entity =>
            {
                entity.Property(i => i.Subtotal).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Discount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Total).HasColumnType("decimal(18,2)");
                entity.Property(i => i.TotalProfit).HasColumnType("decimal(18,2)");

                entity.HasOne(i => i.Store)
                    .WithMany()
                    .HasForeignKey(i => i.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(i => new { i.StoreId, i.ClientInvoiceId })
                    .IsUnique()
                    .HasFilter("[ClientInvoiceId] IS NOT NULL");
            });

            builder.Entity<InvoiceItem>(entity =>
            {
                entity.Property(ii => ii.UnitPrice).HasColumnType("decimal(18,2)");
                entity.Property(ii => ii.UnitCostPrice).HasColumnType("decimal(18,2)");
                entity.Property(ii => ii.LineTotal).HasColumnType("decimal(18,2)");

                entity.HasOne(ii => ii.Invoice)
                    .WithMany(i => i.Items)
                    .HasForeignKey(ii => ii.InvoiceId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ii => ii.Product)
                    .WithMany()
                    .HasForeignKey(ii => ii.ProductId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Purchase>(entity =>
            {
                entity.Property(p => p.TotalAmount).HasColumnType("decimal(18,2)");

                entity.HasOne(p => p.Store)
                    .WithMany()
                    .HasForeignKey(p => p.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<PurchaseItem>(entity =>
            {
                entity.Property(pi => pi.UnitCost).HasColumnType("decimal(18,2)");
                entity.Property(pi => pi.LineTotal).HasColumnType("decimal(18,2)");

                entity.HasOne(pi => pi.Purchase)
                    .WithMany(p => p.Items)
                    .HasForeignKey(pi => pi.PurchaseId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(pi => pi.Product)
                    .WithMany()
                    .HasForeignKey(pi => pi.ProductId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Expense>(entity =>
            {
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.Store)
                    .WithMany()
                    .HasForeignKey(e => e.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
