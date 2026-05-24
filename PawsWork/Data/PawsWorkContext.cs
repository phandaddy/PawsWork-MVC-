using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using PawsWork.Models;

namespace PawsWork.Data;

public partial class PawsWorkContext : DbContext
{
    public PawsWorkContext()
    {
    }

    public PawsWorkContext(DbContextOptions<PawsWorkContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ActivityLog> ActivityLogs { get; set; }

    public virtual DbSet<BlogPost> BlogPosts { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<Faq> Faqs { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Pet> Pets { get; set; }

    public virtual DbSet<PetRating> PetRatings { get; set; }

    public virtual DbSet<Shift> Shifts { get; set; }

    public virtual DbSet<ShiftCapacity> ShiftCapacities { get; set; }

    public virtual DbSet<Transaction> Transactions { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<VwDashboard> VwDashboards { get; set; }

    public virtual DbSet<VwPetAvgRating> VwPetAvgRatings { get; set; }

    public virtual DbSet<Wallet> Wallets { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=PawsWork;Integrated Security=True;Connect Timeout=30;Encrypt=True;Trust Server Certificate=False;Application Intent=ReadWrite;Multi Subnet Failover=False;Command Timeout=30");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("PK__Activity__5E54864853A1C884");

            entity.HasIndex(e => e.BookingId, "IX_ActivityLogs_BookingId");

            entity.Property(e => e.ActivityType).HasMaxLength(20);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.LoggedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Title).HasMaxLength(100);

            entity.HasOne(d => d.Booking).WithMany(p => p.ActivityLogs)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ActivityL__Booki__17F790F9");

            entity.HasOne(d => d.Pet).WithMany(p => p.ActivityLogs)
                .HasForeignKey(d => d.PetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ActivityL__PetId__18EBB532");
        });

        modelBuilder.Entity<BlogPost>(entity =>
        {
            entity.HasKey(e => e.PostId).HasName("PK__BlogPost__AA126018F64F82FF");

            entity.Property(e => e.AuthorName).HasMaxLength(100);
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.CoverEmoji).HasMaxLength(10);
            entity.Property(e => e.IsPublished).HasDefaultValue(true);
            entity.Property(e => e.Summary).HasMaxLength(500);
            entity.Property(e => e.Title).HasMaxLength(200);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingId).HasName("PK__Bookings__73951AEDBCBAE777");

            entity.HasIndex(e => e.WorkDate, "IX_Bookings_Date");

            entity.HasIndex(e => e.PetId, "IX_Bookings_PetId");

            entity.HasIndex(e => e.Status, "IX_Bookings_Status");

            entity.HasIndex(e => new { e.WorkDate, e.ShiftId }, "IX_Bookings_WorkDate_ShiftId");

            entity.HasIndex(e => new { e.PetId, e.WorkDate, e.ShiftId }, "UQ_Booking_Pet_Date_Shift").IsUnique();

            entity.Property(e => e.CanCancel).HasDefaultValue(true);
            entity.Property(e => e.CostVnd).HasColumnName("CostVND");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("pending");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Pet).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.PetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Bookings__PetId__778AC167");

            entity.HasOne(d => d.Shift).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ShiftId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Bookings__ShiftI__787EE5A0");
        });

        modelBuilder.Entity<Faq>(entity =>
        {
            entity.HasKey(e => e.FaqId).HasName("PK__FAQ__9C741C4397C791FE");

            entity.ToTable("FAQ");

            entity.Property(e => e.Answer).HasMaxLength(1000);
            entity.Property(e => e.Question).HasMaxLength(300);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotifId).HasName("PK__Notifica__DDBFF33322446049");

            entity.HasIndex(e => e.UserId, "IX_Notifications_UserId");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Icon).HasMaxLength(10);
            entity.Property(e => e.Message).HasMaxLength(500);
            entity.Property(e => e.RedirectUrl).HasMaxLength(300);
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Notificat__UserI__1EA48E88");
        });

        modelBuilder.Entity<Pet>(entity =>
        {
            entity.HasKey(e => e.PetId).HasName("PK__Pets__48E53862B7FA46A5");

            entity.HasIndex(e => e.OwnerId, "IX_Pets_OwnerId");

            entity.HasIndex(e => e.Status, "IX_Pets_Status");

            entity.Property(e => e.Breed).HasMaxLength(100);
            entity.Property(e => e.Color).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Gender).HasMaxLength(10);
            entity.Property(e => e.Health)
                .HasMaxLength(30)
                .HasDefaultValue("under-review");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.PhotoUrl).HasMaxLength(500);
            entity.Property(e => e.Species).HasMaxLength(30);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("pending");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.WeightKg).HasColumnType("decimal(4, 1)");

            entity.HasOne(d => d.Owner).WithMany(p => p.Pets)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Pets__OwnerId__628FA481");
        });

        modelBuilder.Entity<PetRating>(entity =>
        {
            entity.HasKey(e => e.RatingId).HasName("PK__PetRatin__FCCDF87CC58BEDD8");

            entity.HasIndex(e => e.BookingId, "IX_PetRatings_BookingId").HasFilter("([BookingId] IS NOT NULL)");

            entity.HasIndex(e => e.BookingId, "UIX_PetRatings_BookingId")
                .IsUnique()
                .HasFilter("([BookingId] IS NOT NULL)");

            entity.Property(e => e.RatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Review).HasMaxLength(500);
            entity.Property(e => e.ReviewerCity).HasMaxLength(50);
            entity.Property(e => e.ReviewerName).HasMaxLength(100);

            entity.HasOne(d => d.Booking).WithOne(p => p.PetRating)
                .HasForeignKey<PetRating>(d => d.BookingId)
                .HasConstraintName("FK_PetRatings_Bookings");

            entity.HasOne(d => d.Pet).WithMany(p => p.PetRatings)
                .HasForeignKey(d => d.PetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PetRating__PetId__6E01572D");
        });

        modelBuilder.Entity<Shift>(entity =>
        {
            entity.HasKey(e => e.ShiftId).HasName("PK__Shifts__C0A838818EB05FB5");

            entity.Property(e => e.BasePayVnd)
                .HasDefaultValue(60000)
                .HasColumnName("BasePayVND");
            entity.Property(e => e.ShiftName).HasMaxLength(30);
        });

        modelBuilder.Entity<ShiftCapacity>(entity =>
        {
            entity.HasKey(e => e.CapacityId).HasName("PK__ShiftCap__5AEEAE1A0AD518CB");

            entity.ToTable("ShiftCapacity");

            entity.HasIndex(e => e.WorkDate, "IX_ShiftCapacity_WorkDate");

            entity.HasIndex(e => new { e.WorkDate, e.ShiftId }, "UQ_Capacity_Date_Shift").IsUnique();

            entity.Property(e => e.MaxSlots).HasDefaultValue(20);

            entity.HasOne(d => d.Shift).WithMany(p => p.ShiftCapacities)
                .HasForeignKey(d => d.ShiftId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ShiftCapa__Shift__02084FDA");
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId).HasName("PK__Transact__55433A6B5D8D6242");

            entity.HasIndex(e => e.BookingId, "IX_Transactions_BookingId").HasFilter("([BookingId] IS NOT NULL)");

            entity.HasIndex(e => e.WalletId, "IX_Transactions_WalletId");

            entity.Property(e => e.AmountVnd).HasColumnName("AmountVND");
            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("completed");
            entity.Property(e => e.TransactedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Type).HasMaxLength(20);

            entity.HasOne(d => d.Booking).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK_Transactions_Bookings");

            entity.HasOne(d => d.Wallet).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.WalletId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Transacti__Walle__114A936A");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C46F4FFA9");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D105346ECDD738").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.AvatarUrl).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<VwDashboard>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_Dashboard");

            entity.Property(e => e.AvatarUrl).HasMaxLength(5);
            entity.Property(e => e.AverageRating).HasColumnType("decimal(38, 6)");
            entity.Property(e => e.BalanceVnd).HasColumnName("BalanceVND");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<VwPetAvgRating>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_PetAvgRating");

            entity.Property(e => e.AvgRating).HasColumnType("decimal(3, 1)");
        });

        modelBuilder.Entity<Wallet>(entity =>
        {
            entity.HasKey(e => e.WalletId).HasName("PK__Wallets__84D4F90E65E2506F");

            entity.HasIndex(e => e.OwnerId, "UQ__Wallets__819385B9A297FB7B").IsUnique();

            entity.Property(e => e.BalanceVnd).HasColumnName("BalanceVND");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Owner).WithOne(p => p.Wallet)
                .HasForeignKey<Wallet>(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Wallets__OwnerId__08B54D69");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
