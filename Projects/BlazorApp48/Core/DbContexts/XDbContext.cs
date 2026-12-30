using Entities;
 
using Microsoft.EntityFrameworkCore;
using Logging;
namespace DbContexts;

public class XDbContext(DbContextOptions<XDbContext> options) : DbContext(options)
 
{

    // Tablolar
 
    public DbSet<ServiceUnit> ServiceUnits { get; set; }

    public DbSet<ServiceRequest> Requests { get; set; }

    public DbSet<LogEntryDb> Logs { get; set; }
    public DbSet<LogEntryTrigger> LogsTrigger { get; set; }

    // Yapılandırma
 
    protected override void OnModelCreating(ModelBuilder modelBuilder)
 
    {
 
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ServiceUnit>().ToTable("ServiceUnit", "Municipality",
        table => table.UseSqlOutputClause(false));
        modelBuilder.Entity<ServiceRequest>().ToTable("ServiceRequest", "Municipality",
        table => table.UseSqlOutputClause(false));

        // Konum: OnModelCreating metodundaki tablo eşlemeleri.
        modelBuilder.Entity<LogEntryDb>().ToTable("Logs", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Level).HasMaxLength(20);
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Category).HasMaxLength(100);
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Operation).HasMaxLength(20);
        modelBuilder.Entity<LogEntryTrigger>().ToTable("Logs_Trigger", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryTrigger>().Property(log => log.Operation).IsUnicode(false);


        modelBuilder.Entity<ServiceUnit>(entity =>
 
        {
 
            entity.Property(e => e.Name).HasMaxLength(100);
 
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

        });

        modelBuilder.Entity<ServiceRequest>(entity =>
 
        {
 
            entity.Property(e => e.Title).HasMaxLength(120);
 
            entity.Property(e => e.Description).HasMaxLength(2000);
 
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

            entity.Property(e => e.Status).HasDefaultValue((byte)0);

            entity.Property(e => e.ImagePath).HasMaxLength(1024);

            entity.HasIndex(e => e.Title)
                .HasDatabaseName("IX_ServiceRequest_Title");

            entity.HasOne(e => e.ServiceUnit)
 
                  .WithMany(d => d.Requests)
 
                  .HasForeignKey(e => e.ServiceUnitId)
 
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("FK_ServiceRequest_ServiceUnit");
 
        });
 
    }
 
}
