using Microsoft.EntityFrameworkCore;
using ShopSphereDAL.Models;
using ShopSphereDAL.Repository;

namespace ShopSphereBLL.Service;

public class SalesService : ISalesService
{
    private readonly IRepository<Sale> _sales;
    private readonly IRepository<Payment> _payments;

    public SalesService(IRepository<Sale> sales, IRepository<Payment> payments)
    {
        _sales = sales;
        _payments = payments;
    }

    private IQueryable<Sale> Filter(DateTime? fromUtc, DateTime? toUtc)
    {
        var sales = _sales.Query()
            .AsNoTracking()
            .Where(sale => _payments.Query().Any(payment =>
                payment.OrderId == sale.OrderId && payment.Status == PaymentStatus.Successful));

        if (fromUtc.HasValue)
        {
            sales = sales.Where(sale => sale.SaleUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            sales = sales.Where(sale => sale.SaleUtc < toUtc.Value);
        }

        return sales;
    }

    public async Task<IReadOnlyList<Sale>> GetAsync(
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        return await Filter(fromUtc, toUtc)
            .OrderByDescending(sale => sale.SaleUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetTotalAsync(
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        return await Filter(fromUtc, toUtc)
            .SumAsync(sale => (decimal?)sale.Amount, cancellationToken) ?? 0m;
    }
}
