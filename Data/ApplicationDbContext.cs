using FarmShare.Models;
using Microsoft.EntityFrameworkCore;
using FarmShare.Enums;

namespace FarmShare.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Review> Reviews { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USERS
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(u => u.Id);

                entity.HasIndex(u => u.Email)
                    .IsUnique();

                entity.Property(u => u.Role)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                entity.Property(u => u.IsActive)
                    .HasDefaultValue(true);

                entity.Property(u => u.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            });

            // EQUIPMENT
            modelBuilder.Entity<Equipment>(entity =>
            {
                entity.ToTable("Equipment");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PricePerDay)
                    .HasPrecision(12, 2);

                entity.Property(e => e.IsAvailable)
                    .HasDefaultValue(true);

                entity.HasIndex(e => e.ProviderId);

                entity.HasOne(e => e.Provider)
                    .WithMany(u => u.EquipmentListings)
                    .HasForeignKey(e => e.ProviderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // BOOKINGS
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.ToTable("Bookings");

                entity.HasKey(b => b.Id);

                entity.Property(b => b.DailyRate)
                    .HasPrecision(12, 2);

                entity.Property(b => b.TotalAmount)
                    .HasPrecision(12, 2);

                entity.Property(b => b.Status)
                    .HasConversion<string>()
                    .HasMaxLength(20)
                   .HasDefaultValue(BookingStatus.Pending);

                entity.Property(b => b.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

                entity.HasIndex(b => b.FarmerId);

                entity.HasIndex(b => new
                {
                    b.EquipmentId,
                    b.Status,
                    b.StartDate,
                    b.EndDate
                });

                entity.HasOne(b => b.Farmer)
                    .WithMany(u => u.FarmerBookings)
                    .HasForeignKey(b => b.FarmerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Equipment)
                    .WithMany(e => e.Bookings)
                    .HasForeignKey(b => b.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // PAYMENTS
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.ToTable("Payments");

                entity.HasKey(p => p.Id);

                entity.Property(p => p.Amount)
                    .HasPrecision(12, 2);

                entity.Property(p => p.Method)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                entity.Property(p => p.Status)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                entity.HasIndex(p => p.BookingId)
                    .IsUnique();

                entity.HasIndex(p => p.RazorpayOrderId)
                    .IsUnique();

                entity.HasIndex(p => p.RazorpayPaymentId)
                    .IsUnique();

                entity.HasOne(p => p.Booking)
                    .WithOne(b => b.Payment)
                    .HasForeignKey<Payment>(p => p.BookingId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // REVIEWS
            modelBuilder.Entity<Review>(entity =>
            {
                entity.ToTable("Reviews");

                entity.HasKey(r => r.Id);

                entity.HasIndex(r => r.BookingId)
                    .IsUnique();

                entity.HasOne(r => r.Booking)
                    .WithOne(b => b.Review)
                    .HasForeignKey<Review>(r => r.BookingId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}