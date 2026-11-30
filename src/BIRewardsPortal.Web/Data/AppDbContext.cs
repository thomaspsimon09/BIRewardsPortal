using BIRewardsPortal.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Reseller> Resellers => Set<Reseller>();
    public DbSet<RegistrationOtp> RegistrationOtps => Set<RegistrationOtp>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<GPConversionRule> GPConversionRules => Set<GPConversionRule>();
    public DbSet<SoaBatch> SoaBatches => Set<SoaBatch>();
    public DbSet<SoaLine> SoaLines => Set<SoaLine>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<PointsLedgerEntry> PointsLedger => Set<PointsLedgerEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLogEntry> AuditLog => Set<AuditLogEntry>();
    public DbSet<NavCustomer> NavCustomers => Set<NavCustomer>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // These key property names don't match EF Core's default convention
        // (Id or {ClassName}Id), so the key must be configured explicitly or
        // EF Core throws "requires a primary key to be defined" at migration time.
        modelBuilder.Entity<RegistrationOtp>().HasKey(o => o.OtpId);
        modelBuilder.Entity<PasswordResetToken>().HasKey(t => t.ResetId);
        modelBuilder.Entity<GPConversionRule>().HasKey(r => r.RuleId);
        modelBuilder.Entity<SoaBatch>().HasKey(b => b.BatchId);
        modelBuilder.Entity<SoaLine>().HasKey(l => l.LineId);
        modelBuilder.Entity<PointsLedgerEntry>().HasKey(p => p.LedgerId);
        modelBuilder.Entity<AuditLogEntry>().HasKey(a => a.AuditId);

        modelBuilder.Entity<Reseller>(e =>
        {
            e.HasIndex(r => r.NavCustomerCode).IsUnique().HasFilter("[NavCustomerCode] <> ''");
            e.HasIndex(r => r.Email).IsUnique();
            e.Property(r => r.NavCustomerCode).HasMaxLength(8);
            e.Property(r => r.CompanyName).HasMaxLength(200);
            e.Property(r => r.Email).HasMaxLength(256);
        });

        modelBuilder.Entity<AdminUser>(e =>
        {
            e.HasIndex(a => a.Email).IsUnique();
        });

        modelBuilder.Entity<Brand>(e =>
        {
            e.HasIndex(b => b.BrandCode).IsUnique();
        });

        modelBuilder.Entity<GPConversionRule>(e =>
        {
            e.Property(r => r.PointsPerBHD).HasColumnType("decimal(10,4)");
        });

        modelBuilder.Entity<SoaLine>(e =>
        {
            e.Property(l => l.GPAmount).HasColumnType("decimal(14,3)");
        });

        modelBuilder.Entity<SoaBatch>(e =>
        {
            e.Property(b => b.TotalGPAmount).HasColumnType("decimal(14,3)");
            e.HasMany(b => b.Lines)
             .WithOne()
             .HasForeignKey(l => l.BatchId);
        });

        modelBuilder.Entity<Campaign>(e =>
        {
            e.Property(c => c.BonusValue).HasColumnType("decimal(10,4)");
        });

        modelBuilder.Entity<PointsLedgerEntry>(e =>
        {
            e.Property(p => p.GPAmount).HasColumnType("decimal(14,3)");
            e.Property(p => p.PointsAmount).HasColumnType("decimal(14,2)");
        });

        modelBuilder.Entity<NavCustomer>(e =>
        {
            e.HasIndex(n => n.NavCustomerCode).IsUnique();
            e.Property(n => n.NavCustomerCode).HasMaxLength(8);
            e.Property(n => n.NavCustomerName).HasMaxLength(200);
            e.Property(n => n.Address).HasMaxLength(500);
        });

        modelBuilder.Entity<Voucher>(e =>
        {
            e.Property(v => v.PointsCost).HasColumnType("decimal(14,2)");
            e.Property(v => v.Name).HasMaxLength(200);
            e.Property(v => v.Brand).HasMaxLength(100);
            e.Property(v => v.Category).HasMaxLength(50);
        });
    }
}
