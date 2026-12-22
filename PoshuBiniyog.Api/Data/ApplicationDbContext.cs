using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.Model.Models;
using System.Security.Claims;

namespace PoshuBiniyog.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        private readonly IHttpContextAccessor _accessor;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            IHttpContextAccessor accessor)
            : base(options)
        {
            _accessor = accessor;
        }

        // Current User
        private ClaimsPrincipal? Viewer =>
            _accessor.HttpContext?.User;

        public int ViewerId =>
            int.TryParse(
                Viewer?.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var id
            ) ? id : 0;

        private bool Admin =>
            Viewer?.IsInRole("Administrator") == true;

        private bool Farm =>
            Viewer?.IsInRole("FarmOwner") == true;

        private bool Investor =>
            Viewer?.IsInRole("Investor") == true;

        // Database Tables
        public DbSet<User> Users { get; set; }

        public DbSet<Animal> Animals { get; set; }

        public DbSet<Investment> Investments { get; set; }

        public DbSet<AnimalExpense> AnimalExpenses { get; set; }

        public DbSet<Payment> Payments { get; set; }

        public DbSet<HealthCheck> HealthChecks { get; set; }

        public DbSet<AnimalDeathReport> AnimalDeathReports
        {
            get;
            set;
        }

        public DbSet<AnimalSale> AnimalSales { get; set; }

        public DbSet<Settlement> Settlements { get; set; }

        public DbSet<InvestmentTerm> InvestmentTerms
        {
            get;
            set;
        }

        public DbSet<Refund> Refunds { get; set; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ==========================
            // USER ACCESS FILTERS
            // ==========================

            modelBuilder.Entity<Animal>()
                .HasQueryFilter(x =>
                    Admin ||
                    Investor ||
                    (Farm && x.FarmOwnerId == ViewerId));

            modelBuilder.Entity<Investment>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Animal.FarmOwnerId == ViewerId));

            modelBuilder.Entity<AnimalExpense>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<Payment>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<HealthCheck>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<AnimalDeathReport>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<AnimalSale>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<Settlement>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<InvestmentTerm>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            modelBuilder.Entity<Refund>()
                .HasQueryFilter(x =>
                    Admin ||
                    (Investor &&
                        x.Investment.InvestorId == ViewerId) ||
                    (Farm &&
                        x.Investment.Animal.FarmOwnerId
                        == ViewerId));

            // ==========================
            // ANIMAL RELATIONSHIP
            // ==========================

            modelBuilder.Entity<Animal>()
                .HasOne(a => a.FarmOwner)
                .WithMany()
                .HasForeignKey(a => a.FarmOwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Investment
            modelBuilder.Entity<Investment>()
                .HasOne(i => i.Investor)
                .WithMany()
                .HasForeignKey(i => i.InvestorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Investment>()
                .HasOne(i => i.Animal)
                .WithMany()
                .HasForeignKey(i => i.AnimalId)
                .OnDelete(DeleteBehavior.Restrict);

            // Animal Expense
            modelBuilder.Entity<AnimalExpense>()
                .HasOne(e => e.Investment)
                .WithMany()
                .HasForeignKey(e => e.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalExpense>()
                .HasOne(e => e.SubmittedBy)
                .WithMany()
                .HasForeignKey(e => e.SubmittedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Investment)
                .WithMany()
                .HasForeignKey(p => p.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Expense)
                .WithMany()
                .HasForeignKey(p => p.ExpenseId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.VerifiedBy)
                .WithMany()
                .HasForeignKey(p => p.VerifiedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Health Check
            modelBuilder.Entity<HealthCheck>()
                .HasOne(h => h.Animal)
                .WithMany()
                .HasForeignKey(h => h.AnimalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HealthCheck>()
                .HasOne(h => h.Investment)
                .WithMany()
                .HasForeignKey(h => h.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HealthCheck>()
                .HasOne(h => h.RecordedBy)
                .WithMany()
                .HasForeignKey(h => h.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Death Report
            modelBuilder.Entity<AnimalDeathReport>()
                .HasOne(d => d.Animal)
                .WithMany()
                .HasForeignKey(d => d.AnimalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalDeathReport>()
                .HasOne(d => d.Investment)
                .WithMany()
                .HasForeignKey(d => d.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalDeathReport>()
                .HasOne(d => d.ReportedBy)
                .WithMany()
                .HasForeignKey(d => d.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalDeathReport>()
                .HasOne(d => d.ReviewedBy)
                .WithMany()
                .HasForeignKey(d => d.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Animal Sale
            modelBuilder.Entity<AnimalSale>()
                .HasOne(s => s.Animal)
                .WithMany()
                .HasForeignKey(s => s.AnimalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalSale>()
                .HasOne(s => s.Investment)
                .WithMany()
                .HasForeignKey(s => s.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalSale>()
                .HasOne(s => s.ReportedBy)
                .WithMany()
                .HasForeignKey(s => s.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AnimalSale>()
                .HasOne(s => s.ApprovedBy)
                .WithMany()
                .HasForeignKey(s => s.ApprovedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Settlement
            modelBuilder.Entity<Settlement>()
                .HasOne(s => s.Investment)
                .WithMany()
                .HasForeignKey(s => s.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Settlement>()
                .HasOne(s => s.AnimalSale)
                .WithMany()
                .HasForeignKey(s => s.AnimalSaleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Settlement>()
                .HasOne(s => s.AnimalDeathReport)
                .WithMany()
                .HasForeignKey(s => s.AnimalDeathReportId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Settlement>()
                .HasOne(s => s.ApprovedBy)
                .WithMany()
                .HasForeignKey(s => s.ApprovedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Investment Terms
            modelBuilder.Entity<InvestmentTerm>()
                .HasOne(t => t.Investment)
                .WithMany()
                .HasForeignKey(t => t.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Refund
            modelBuilder.Entity<Refund>()
                .HasOne(r => r.Investment)
                .WithMany()
                .HasForeignKey(r => r.InvestmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Refund>()
                .HasOne(r => r.Settlement)
                .WithMany()
                .HasForeignKey(r => r.SettlementId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Refund>()
                .HasOne(r => r.ProcessedBy)
                .WithMany()
                .HasForeignKey(r => r.ProcessedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Constraints
            modelBuilder.Entity<Animal>()
                .HasIndex(a => a.AnimalCode)
                .IsUnique();

            modelBuilder.Entity<Settlement>()
                .HasIndex(s => s.InvestmentId)
                .IsUnique();

            modelBuilder.Entity<InvestmentTerm>()
                .HasIndex(t => t.InvestmentId)
                .IsUnique();

            // Decimal Precision
            modelBuilder.Entity<Animal>()
                .Property(a => a.PurchasePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Animal>()
                .Property(a => a.EstimatedMonthlyCost)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Investment>()
                .Property(i => i.PurchasePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<AnimalExpense>()
                .Property(e => e.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Settlement>()
                .Property(s => s.NetProfit)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Settlement>()
                .Property(s => s.OutstandingAmount)
                .HasPrecision(18, 2);
        }
    }
}