using Microsoft.EntityFrameworkCore;
using SparepartApi.Models.Entities;

namespace SparepartApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Part> Parts => Set<Part>();
    public DbSet<PartUnit> PartUnits => Set<PartUnit>();
    public DbSet<PartStockBalance> PartStockBalances => Set<PartStockBalance>();
    public DbSet<PartMovement> PartMovements => Set<PartMovement>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<CategoryPart> CategoryParts => Set<CategoryPart>();
    public DbSet<EquivalentPart> EquivalentParts => Set<EquivalentPart>();
    public DbSet<ProjectGroup> ProjectGroups => Set<ProjectGroup>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<AtmModel> AtmModels => Set<AtmModel>();
    public DbSet<AtmModelPart> AtmModelParts => Set<AtmModelPart>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<DeviceInfo> DeviceInfos => Set<DeviceInfo>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserLocationAccess> UserLocationAccesses => Set<UserLocationAccess>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<User> Users => Set<User>();
    public DbSet<PartRequest> PartRequests => Set<PartRequest>();
    public DbSet<PartImage> PartImages => Set<PartImage>();

    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockCountLine> StockCountLines => Set<StockCountLine>();
    public DbSet<DisposalRequest> DisposalRequests => Set<DisposalRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSettings> SystemSettings => Set<SystemSettings>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Part>().HasIndex(x => x.PartNo).IsUnique();
        b.Entity<PartUnit>().HasIndex(x => x.SerialNo).IsUnique();
        b.Entity<PartStockBalance>().HasIndex(x => new { x.PartId, x.LocationId }).IsUnique();
        b.Entity<Category>().HasIndex(x => x.CategoryName).IsUnique();
        b.Entity<AtmModel>().HasIndex(x => x.ModelCode).IsUnique();
        b.Entity<Role>().HasIndex(x => x.RoleName).IsUnique();
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<User>().HasIndex(x => x.Email).IsUnique();

        b.Entity<CategoryPart>().HasKey(x => new { x.CategoryId, x.PartId });
        b.Entity<AtmModelPart>().HasKey(x => new { x.AtmModelId, x.PartId });
        b.Entity<UserLocationAccess>().HasKey(x => new { x.UserId, x.LocationId });

        b.Entity<EquivalentPart>().HasKey(x => x.EquivalentPartRowId);
        b.Entity<EquivalentPart>()
            .HasIndex(x => new { x.PartId, x.EquivalentPartId }).IsUnique();
        b.Entity<EquivalentPart>()
            .HasOne(x => x.Part).WithMany().HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<EquivalentPart>()
            .HasOne(x => x.EquivalentPartRef).WithMany().HasForeignKey(x => x.EquivalentPartId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<PartMovement>()
            .HasOne(x => x.FromLocation).WithMany().HasForeignKey(x => x.FromLocationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PartMovement>()
            .HasOne(x => x.ToLocation).WithMany().HasForeignKey(x => x.ToLocationId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<ReturnRequest>()
            .HasOne(x => x.FromLocation).WithMany().HasForeignKey(x => x.FromLocationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReturnRequest>()
            .HasOne(x => x.ToLocation).WithMany().HasForeignKey(x => x.ToLocationId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<StockTransfer>()
            .HasOne(x => x.FromLocation).WithMany().HasForeignKey(x => x.FromLocationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<StockTransfer>()
            .HasOne(x => x.ToLocation).WithMany().HasForeignKey(x => x.ToLocationId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Ticket>()
            .HasOne(x => x.RequestedPart).WithMany().HasForeignKey(x => x.RequestedPartId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Ticket>()
            .HasOne(x => x.ApprovedPart).WithMany().HasForeignKey(x => x.ApprovedPartId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<GoodsReceipt>().Property(x => x.HandlingCost).HasPrecision(18, 2);
        b.Entity<PartMovement>().Property(x => x.Cost).HasPrecision(18, 2);
        b.Entity<ReturnRequest>().Property(x => x.ReturnLogisticsCost).HasPrecision(18, 2);
        b.Entity<Ticket>().Property(x => x.LogisticsCost).HasPrecision(18, 2);
    }
}
