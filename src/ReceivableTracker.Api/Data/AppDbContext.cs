using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.ContactName).HasMaxLength(50);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.TaxId).HasMaxLength(8);
            e.Property(x => x.Address).HasMaxLength(200);
        });

        modelBuilder.Entity<Invoice>(e =>
        {
            e.ToTable("invoices");
            e.Property(x => x.InvoiceNo).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.InvoiceNo).IsUnique();

            // 金額一律用 numeric，避免浮點誤差
            e.Property(x => x.Subtotal).HasPrecision(14, 2);
            e.Property(x => x.Tax).HasPrecision(14, 2);
            e.Property(x => x.Total).HasPrecision(14, 2);

            // enum 存成文字，資料庫裡直接看得懂
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            e.Property(x => x.Note).HasMaxLength(500);

            // 客戶有請款單時不能直接刪掉客戶
            e.HasOne(x => x.Customer)
             .WithMany(c => c.Invoices)
             .HasForeignKey(x => x.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceItem>(e =>
        {
            e.ToTable("invoice_items");
            e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(10);
            e.Property(x => x.Quantity).HasPrecision(12, 2);
            e.Property(x => x.UnitPrice).HasPrecision(14, 2);
            e.Property(x => x.Amount).HasPrecision(14, 2);

            // 刪除請款單時一併刪除品項
            e.HasOne(x => x.Invoice)
             .WithMany(i => i.Items)
             .HasForeignKey(x => x.InvoiceId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("payments");
            e.Property(x => x.Amount).HasPrecision(14, 2);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasIndex(x => x.InvoiceId);

            // 有收款紀錄的請款單不能被刪掉，避免帳目憑空消失
            e.HasOne(x => x.Invoice)
             .WithMany(i => i.Payments)
             .HasForeignKey(x => x.InvoiceId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Quote>(e =>
        {
            e.ToTable("quotes");
            e.Property(x => x.QuoteNo).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.QuoteNo).IsUnique();
            e.Property(x => x.Subtotal).HasPrecision(14, 2);
            e.Property(x => x.Tax).HasPrecision(14, 2);
            e.Property(x => x.Total).HasPrecision(14, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(500);

            e.HasOne(x => x.Customer)
             .WithMany(c => c.Quotes)
             .HasForeignKey(x => x.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);

            // 轉出的請款單被刪掉（只有草稿能刪）時，報價單的連結清空即可
            e.HasOne(x => x.Invoice)
             .WithMany()
             .HasForeignKey(x => x.InvoiceId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<QuoteItem>(e =>
        {
            e.ToTable("quote_items");
            e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(10);
            e.Property(x => x.Quantity).HasPrecision(12, 2);
            e.Property(x => x.UnitPrice).HasPrecision(14, 2);
            e.Property(x => x.Amount).HasPrecision(14, 2);

            e.HasOne(x => x.Quote)
             .WithMany(q => q.Items)
             .HasForeignKey(x => x.QuoteId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
