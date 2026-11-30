using BIRewardsPortal.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Services;

// Single source of truth for "available points" wherever it's shown or checked.
//
// Available balance = every Approved ledger row (earnings, adjustments, reversals,
// and approved redemptions - which are negative) PLUS any Redemption row still
// Pending approval (also negative). A pending redemption has to reserve its points
// immediately, or a reseller could submit several redemption requests against the
// same balance while they all sit waiting for approval.
//
// Earnings that are themselves still Pending (e.g. an unapproved SOA batch) do NOT
// count - only Approved earnings are spendable.
public class PointsBalanceService
{
    private readonly AppDbContext _db;

    public PointsBalanceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<decimal> GetAvailableBalanceAsync(int resellerId)
    {
        return await _db.PointsLedger
            .Where(p => p.ResellerId == resellerId &&
                (p.Status == "Approved" || (p.SourceType == "Redemption" && p.Status == "Pending")))
            .SumAsync(p => (decimal?)p.PointsAmount) ?? 0m;
    }
}
