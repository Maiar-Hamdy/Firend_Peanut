using FriendPeanut.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<StockDocument> StockDocuments { get; set; } = null!;
        public DbSet<StockDocumentLine> StockDocumentLines { get; set; } = null!;
        public DbSet<ProductionOrder> ProductionOrders { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<StockDocument>(entity => {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.IdempotencyKey).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.IdempotencyKey).IsUnique();
                entity.Property(e => e.Version).IsConcurrencyToken();
            });
            
            modelBuilder.Entity<StockDocumentLine>(entity => {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Quantity).HasPrecision(18, 4);
                entity.Property(e => e.UnitCost).HasPrecision(18, 4);
                entity.HasOne<StockDocument>().WithMany(d => d.Lines).HasForeignKey(e => e.StockDocumentId).OnDelete(DeleteBehavior.Cascade);
            });
            
            modelBuilder.Entity<ProductionOrder>(entity => { 
                entity.HasKey(e => e.Id); 
            });
        }
    }
}
