using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using EngineeringLogisticService.Models;

namespace EngineeringLogisticService.Data
{
    public class ApplicationDbContext : IdentityDbContext<Employee>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Part> Parts { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<RevisionRequest> RevisionRequests { get; set; }
        public DbSet<PartEditRequest> PartEditRequests { get; set; }
        public DbSet<PartDeleteRequest> PartDeleteRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Part>()
                .HasIndex(p => p.PartNumber)
                .IsUnique();
            builder.Entity<Part>()
                .HasQueryFilter(p => !p.IsDeleted);

            builder.Entity<Employee>()
                .HasIndex(e => e.EmployeeBadgeNumber)
                .IsUnique();
            builder.Entity<PartDeleteRequest>()
                .HasOne(r => r.Part)
                .WithMany()
                .HasForeignKey(r => r.PartId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PartDeleteRequest>()
                .HasOne(r => r.RequestingEmployee)
                .WithMany()
                .HasForeignKey(r => r.RequestingEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PartDeleteRequest>()
                .HasOne(r => r.ApprovingManager)
                .WithMany()
                .HasForeignKey(r => r.ApprovingManagerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
