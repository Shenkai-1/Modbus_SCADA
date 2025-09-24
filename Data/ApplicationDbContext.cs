using Microsoft.EntityFrameworkCore;
using PM5320Manager.Models;

namespace PM5320Manager.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Device> Devices { get; set; }
        public DbSet<DeviceParameter> DeviceParameters { get; set; }
        public DbSet<DeviceReading> DeviceReadings { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<Alarm> Alarms { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Device entity
            modelBuilder.Entity<Device>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.IpAddress).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.IpAddress).IsUnique();
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("datetime('now')");
            });

            // Configure DeviceParameter entity
            modelBuilder.Entity<DeviceParameter>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
                entity.Property(e => e.DataType).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Unit).HasMaxLength(10);
                entity.Property(e => e.FunctionCode).IsRequired().HasMaxLength(10);
                entity.HasIndex(e => e.Code).IsUnique();
            });

            // Configure DeviceReading entity
            modelBuilder.Entity<DeviceReading>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ReadingTime).HasDefaultValueSql("datetime('now')");
                entity.Property(e => e.ReadingStatus).HasMaxLength(20);
                
                // Configure relationships
                entity.HasOne(e => e.Device)
                    .WithMany(d => d.DeviceReadings)
                    .HasForeignKey(e => e.DeviceId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.DeviceParameter)
                    .WithMany(p => p.DeviceReadings)
                    .HasForeignKey(e => e.DeviceParameterId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                // Create composite index for performance
                entity.HasIndex(e => new { e.DeviceId, e.DeviceParameterId, e.ReadingTime });
            });

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(100);
                entity.Property(e => e.FirstName).HasMaxLength(50);
                entity.Property(e => e.LastName).HasMaxLength(50);
                entity.Property(e => e.Role).HasMaxLength(20).HasDefaultValue("User");
                entity.Property(e => e.Notes).HasMaxLength(500);
                
                // Create unique indexes
                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();
                
                // Set default values
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("datetime('now')");
            });

            // Configure Area entity
            modelBuilder.Entity<Area>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("datetime('now')");
            });

            // Configure Alarm entity
            modelBuilder.Entity<Alarm>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CurrentValue).IsRequired();
                entity.Property(e => e.Type).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Active");
                entity.Property(e => e.AlarmMessage).HasMaxLength(255);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("datetime('now')");
                
                // Configure relationships
                entity.HasOne(e => e.Device)
                    .WithMany()
                    .HasForeignKey(e => e.DeviceId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.DeviceParameter)
                    .WithMany()
                    .HasForeignKey(e => e.ParameterId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                // Create indexes for performance
                entity.HasIndex(e => new { e.DeviceId, e.ParameterId, e.Status });
                entity.HasIndex(e => e.CreatedAt);
            });

            // Configure Device-Area relationship
            modelBuilder.Entity<Device>(entity =>
            {
                entity.HasOne(d => d.AreaNavigation)
                    .WithMany(a => a.Devices)
                    .HasForeignKey(d => d.AreaId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
} 