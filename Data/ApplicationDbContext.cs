using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccineRecord> VaccineRecords => Set<VaccineRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tabloları (AspNetUsers, AspNetRoles ...) için gerekli.
        base.OnModelCreating(builder);

        builder.Entity<Clinic>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<ServiceItem>(e =>
        {
            e.Property(s => s.Price).HasPrecision(10, 2);
            e.HasOne(s => s.Clinic)
                .WithMany(c => c.ServiceItems)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Veterinarian>(e =>
        {
            e.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bir kullanıcı hesabı en fazla bir veteriner kaydına bağlanabilir.
            e.HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(v => v.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");

            // Veterinerin verebildiği hizmetler: ara tablo üzerinden çoka-çok ilişki.
            // Veteriner veya hizmet silinirse yalnızca eşleştirme satırları silinir.
            e.HasMany(v => v.ServiceItems)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianServiceItems"));
        });

        builder.Entity<VetAvailability>(e =>
        {
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
            e.ToTable(t => t.HasCheckConstraint("CK_VetAvailability_Time", "[EndTime] > [StartTime]"));
        });

        builder.Entity<Pet>(e =>
        {
            e.Property(p => p.WeightKg).HasPrecision(5, 2);
            e.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => p.OwnerId);
        });

        builder.Entity<VaccineRecord>(e =>
        {
            e.HasOne(r => r.Pet)
                .WithMany(p => p.VaccineRecords)
                .HasForeignKey(r => r.PetId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Veterinarian)
                .WithMany()
                .HasForeignKey(r => r.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => r.NextDueDate);
        });

        builder.Entity<Appointment>(e =>
        {
            e.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            // SQL Server'da "multiple cascade paths" hatasını önlemek ve geçmiş randevu
            // kayıtlarını korumak için veteriner/hizmet silinirken randevular silinmez.
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.ServiceItem)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceItemId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(a => a.Price).HasPrecision(10, 2);

            // Çakışma kontrolü sorguları (veteriner + zaman aralığı) için indeks.
            e.HasIndex(a => new { a.VeterinarianId, a.StartTime });
            e.ToTable(t => t.HasCheckConstraint("CK_Appointment_Time", "[EndTime] > [StartTime]"));
        });
    }
}
