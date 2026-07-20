using SparepartApi.Data;
using SparepartApi.Models.Entities;

namespace SparepartApi.Services;

/// <summary>
/// Single choke point for every stock mutation. All controllers that receive, issue, transfer,
/// return, dispose, or adjust stock must go through this service — never touch PartStockBalance
/// or PartUnit directly — so PartMovement stays the authoritative, reconcilable ledger.
/// </summary>
public class StockService
{
    private readonly AppDbContext _db;
    public StockService(AppDbContext db) => _db = db;

    /// <summary>BULK: adjust PartStockBalance at one location and log the movement. SERIAL parts use AdjustUnit instead.</summary>
    public PartMovement AdjustBulk(
        long partId, long? fromLocationId, long? toLocationId, int quantity, string condition,
        string movementType, string? refType, string? refId, long createdByUserId,
        string? remark = null, string? lotNo = null, decimal? cost = null)
    {
        if (quantity <= 0) throw new InvalidOperationException("Quantity must be greater than 0.");

        if (fromLocationId.HasValue)
        {
            var fromBal = _db.PartStockBalances.FirstOrDefault(s => s.PartId == partId && s.LocationId == fromLocationId);
            var available = condition == "Defective" ? fromBal?.DefectiveQty ?? 0 : fromBal?.GoodQty ?? 0;
            if (fromBal == null || available < quantity)
                throw new InvalidOperationException("Insufficient stock at source location.");
            if (condition == "Defective") fromBal.DefectiveQty -= quantity; else fromBal.GoodQty -= quantity;
            fromBal.UpdatedAt = DateTime.UtcNow;
        }

        if (toLocationId.HasValue)
        {
            var toBal = _db.PartStockBalances.FirstOrDefault(s => s.PartId == partId && s.LocationId == toLocationId);
            if (toBal == null)
            {
                toBal = new PartStockBalance { PartId = partId, LocationId = toLocationId.Value };
                _db.PartStockBalances.Add(toBal);
            }
            if (condition == "Defective") toBal.DefectiveQty += quantity; else toBal.GoodQty += quantity;
            toBal.UpdatedAt = DateTime.UtcNow;
        }

        var mv = new PartMovement
        {
            PartId = partId,
            PartUnitId = null,
            MovementType = movementType,
            Quantity = quantity,
            Condition = condition,
            FromLocationId = fromLocationId,
            ToLocationId = toLocationId,
            LotNo = lotNo,
            Remark = remark,
            RefType = refType,
            RefId = refId,
            Cost = cost,
            CreatedByUserId = createdByUserId,
        };
        _db.PartMovements.Add(mv);
        _db.SaveChanges();
        return mv;
    }

    /// <summary>SERIAL: move/update a single PartUnit and log the movement (Quantity is always 1).</summary>
    public PartMovement AdjustUnit(
        long partUnitId, long? toLocationId, string newStatus, string movementType,
        string? refType, string? refId, long createdByUserId, string? remark = null, decimal? cost = null)
    {
        var unit = _db.PartUnits.Find(partUnitId)
            ?? throw new InvalidOperationException("PartUnit not found.");
        var fromLocationId = unit.CurrentLocationId;

        unit.Status = newStatus;
        if (toLocationId.HasValue) unit.CurrentLocationId = toLocationId;

        var mv = new PartMovement
        {
            PartId = unit.PartId,
            PartUnitId = unit.PartUnitId,
            MovementType = movementType,
            Quantity = 1,
            Condition = "Good",
            FromLocationId = fromLocationId,
            ToLocationId = toLocationId,
            Remark = remark,
            RefType = refType,
            RefId = refId,
            Cost = cost,
            CreatedByUserId = createdByUserId,
        };
        _db.PartMovements.Add(mv);
        _db.SaveChanges();
        return mv;
    }

    public int GetOnHand(long partId, long locationId, string condition = "Good")
    {
        var bal = _db.PartStockBalances.FirstOrDefault(s => s.PartId == partId && s.LocationId == locationId);
        if (bal == null) return 0;
        return condition == "Defective" ? bal.DefectiveQty : bal.GoodQty;
    }
}
