using Entities;
 
using Microsoft.EntityFrameworkCore;
using Logging;
namespace DbContexts;

public class XDbContext(DbContextOptions<XDbContext> options) : DbContext(options)
 
{

    // Tablolar
 
    public DbSet<Department> Departments { get; set; }

    public DbSet<Student> Students { get; set; }

    public DbSet<LogEntryDb> Logs { get; set; }
    public DbSet<LogEntryTrigger> LogsTrigger { get; set; }

    // Yapılandırma
 
    protected override void OnModelCreating(ModelBuilder modelBuilder)
 
    {
 
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>().ToTable("Department", "School",
        table => table.UseSqlOutputClause(false));
        modelBuilder.Entity<Student>().ToTable("Student", "School",
        table => table.UseSqlOutputClause(false));

        // Konum: OnModelCreating metodundaki tablo eşlemeleri.
        modelBuilder.Entity<LogEntryDb>().ToTable("Logs", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Level).HasMaxLength(20);
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Category).HasMaxLength(100);
        modelBuilder.Entity<LogEntryDb>().Property(log => log.Operation).HasMaxLength(20);
        modelBuilder.Entity<LogEntryTrigger>().ToTable("Logs_Trigger", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryTrigger>().Property(log => log.Operation).IsUnicode(false);


        modelBuilder.Entity<Department>(entity =>
 
        {
 
            entity.Property(e => e.Name).HasMaxLength(100);
 
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

        });

        modelBuilder.Entity<Student>(entity =>
 
        {
 
            entity.Property(e => e.FirstName).HasMaxLength(50);
 
            entity.Property(e => e.LastName).HasMaxLength(50);
 
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

            entity.Property(e => e.Gender).HasDefaultValue((byte)0);

            entity.Property(e => e.ImagePath).HasMaxLength(1024);

            entity.HasIndex(e => new { e.FirstName, e.LastName })
                .HasDatabaseName("IX_Student_FirstNameLastName");

            entity.HasOne(e => e.Department)
 
                  .WithMany(d => d.Students)
 
                  .HasForeignKey(e => e.DepartmentId)
 
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("FK_Student_Department");
 
        });
 
    }
 
}