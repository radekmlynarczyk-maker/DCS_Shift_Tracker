using DcsShiftTracker.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ShiftLog> ShiftLogs { get; set; }
        public DbSet<ProcessArea> ProcessAreas { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Usunięcie operatora nie kasuje wpisów w kaskadzie - zapobiega utracie historii zmian
            builder.Entity<ShiftLog>()
                .HasOne(s => s.User)
                .WithMany(u => u.ShiftLogs)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Usunięcie obszaru zeruje powiązanie we wpisach
            builder.Entity<ShiftLog>()
                .HasOne(s => s.Area)
                .WithMany(a => a.ShiftLogs)
                .HasForeignKey(s => s.AreaId)
                .OnDelete(DeleteBehavior.SetNull);

            // Kontynuacja wpisu: relacja wpisu do samego siebie. SQL Server nie pozwala
            // na kaskadę ani SET NULL w relacji zwrotnej, więc łańcuch porządkuje kontroler.
            builder.Entity<ShiftLog>()
                .HasOne(s => s.PreviousLog)
                .WithMany()
                .HasForeignKey(s => s.PreviousLogId)
                .OnDelete(DeleteBehavior.NoAction);

            // Indeksy przyspieszające filtrowanie wpisów
            builder.Entity<ShiftLog>().HasIndex(s => s.TagName);
            builder.Entity<ShiftLog>().HasIndex(s => new { s.UserId, s.CreatedAt });
        }
    }
}
