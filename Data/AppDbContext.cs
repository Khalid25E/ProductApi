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
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerPayment> CustomerPayments { get; set; }
        public DbSet<SalesReturn> SalesReturns { get; set; }
        public DbSet<SalesReturnItem> SalesReturnItems { get; set; }
        public DbSet<CashShift> CashShifts { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ضبط الأعمدة العشرية decimal(18,2)
            builder.Entity<Product>(entity =>
            {
                entity.Property(p => p.Price).HasColumnType("decimal(18,2)");
                entity.Property(p => p.CostPrice).HasColumnType("decimal(18,2)");
                entity.Property(p => p.SecondaryUnitPrice).HasColumnType("decimal(18,2)");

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

            builder.Entity<Customer>(entity =>
            {
                entity.HasOne(c => c.Store)
                    .WithMany()
                    .HasForeignKey(c => c.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.StoreId, c.Name });
            });

            builder.Entity<Invoice>(entity =>
            {
                entity.Property(i => i.Subtotal).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Discount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Total).HasColumnType("decimal(18,2)");
                entity.Property(i => i.TotalProfit).HasColumnType("decimal(18,2)");
                entity.Property(i => i.PaidAmount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.ReturnedAmount).HasColumnType("decimal(18,2)");

                entity.HasOne(i => i.Store)
                    .WithMany()
                    .HasForeignKey(i => i.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(i => i.Customer)
                    .WithMany()
                    .HasForeignKey(i => i.CustomerId)
                    .OnDelete(DeleteBehavior.SetNull);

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

            builder.Entity<CustomerPayment>(entity =>
            {
                entity.Property(cp => cp.Amount).HasColumnType("decimal(18,2)");

                entity.HasOne(cp => cp.Store)
                    .WithMany()
                    .HasForeignKey(cp => cp.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cp => cp.Customer)
                    .WithMany()
                    .HasForeignKey(cp => cp.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cp => cp.Invoice)
                    .WithMany()
                    .HasForeignKey(cp => cp.InvoiceId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<SalesReturn>(entity =>
            {
                entity.Property(sr => sr.TotalRefundAmount).HasColumnType("decimal(18,2)");
                entity.Property(sr => sr.TotalProfitImpact).HasColumnType("decimal(18,2)");

                entity.HasOne(sr => sr.Store)
                    .WithMany()
                    .HasForeignKey(sr => sr.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(sr => sr.Invoice)
                    .WithMany()
                    .HasForeignKey(sr => sr.InvoiceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SalesReturnItem>(entity =>
            {
                entity.Property(sri => sri.UnitPrice).HasColumnType("decimal(18,2)");
                entity.Property(sri => sri.UnitCostPrice).HasColumnType("decimal(18,2)");
                entity.Property(sri => sri.LineRefundTotal).HasColumnType("decimal(18,2)");

                entity.HasOne(sri => sri.SalesReturn)
                    .WithMany(sr => sr.Items)
                    .HasForeignKey(sri => sri.SalesReturnId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(sri => sri.InvoiceItem)
                    .WithMany()
                    .HasForeignKey(sri => sri.InvoiceItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(sri => sri.Product)
                    .WithMany()
                    .HasForeignKey(sri => sri.ProductId)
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

            builder.Entity<CashShift>(entity =>
            {
                entity.Property(cs => cs.OpeningBalance).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.CashSalesTotal).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.CreditSalesTotal).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.CashRefundsTotal).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.CustomerPaymentsTotal).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.ExpensesTotal).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.ExpectedCash).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.ActualCash).HasColumnType("decimal(18,2)");
                entity.Property(cs => cs.Difference).HasColumnType("decimal(18,2)");

                entity.HasOne(cs => cs.Store)
                    .WithMany()
                    .HasForeignKey(cs => cs.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cs => cs.User)
                    .WithMany()
                    .HasForeignKey(cs => cs.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(cs => new { cs.StoreId, cs.UserId, cs.IsOpen });
            });
        }
    }
}
