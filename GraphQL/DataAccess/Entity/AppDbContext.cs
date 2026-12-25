using Microsoft.EntityFrameworkCore;

namespace GraphQL.DataAccess.Entity
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Train> Trains => Set<Train>();
        public DbSet<Carriage> Carriages => Set<Carriage>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<Passenger> Passengers => Set<Passenger>();
        public DbSet<Seller> Sellers => Set<Seller>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Train>()
                .HasIndex(t => t.Number)
                .IsUnique();

            modelBuilder.Entity<Carriage>()
                .HasIndex(c => new { c.TrainId, c.Number })
                .IsUnique();

            modelBuilder.Entity<Ticket>()
                .HasIndex(t => new { t.CarriageId, t.SeatNumber })
                .IsUnique();

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Train)
                .WithMany(t => t.Tickets)
                .HasForeignKey(t => t.TrainId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Carriage)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CarriageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Passenger)
                .WithMany(p => p.Tickets)
                .HasForeignKey(t => t.PassengerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Seller)
                .WithMany(s => s.Tickets)
                .HasForeignKey(t => t.SellerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Passenger>()
                .HasIndex(p => p.Passport)
                .IsUnique();

            modelBuilder.Entity<Seller>()
                .HasIndex(s => s.PersonnelNumber)
                .IsUnique();

            modelBuilder.Entity<Ticket>()
                .Property(t => t.Price)
                .HasPrecision(10, 2);
        }
    }
}
