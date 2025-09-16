using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProductsApi.Domain.Entities;                 // Product
using ProductsApi.Infrastructure.Persistence;      // ProductsDbContext
using Shared.Contracts.Messages;

namespace QueueWorker.Infrastructure;

public class ProductUpsertService
{
    private readonly ProductsDbContext _db;
    private readonly ILogger<ProductUpsertService> _logger;

    public ProductUpsertService(ProductsDbContext db, ILogger<ProductUpsertService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task UpsertAsync(ProductPublishedMessage m, CancellationToken ct)
    {
        try
        {
            // Buscar por ExternalId (Este es el índice único en la tabla Products)
            var entity = await _db.Products.AsNoTracking()  // AsNoTracking porque quizá actualicemos vía ExecuteUpdate
                .FirstOrDefaultAsync(x => x.ExternalId == m.ExternalId, ct);

            if (entity == null)
            {
                // ⬇️ Inserción: usa el constructor requerido de tu entidad
                var newProduct = new Product(
                    m.ExternalId,
                    m.Name,
                    m.Price,
                    m.Currency,
                    DateTime.UtcNow
                );

                _db.Products.Add(newProduct);
                await _db.SaveChangesAsync(ct);

                _logger.LogInformation("INSERT ✅ Product {ExternalId} (CorrelationId {CorrelationId})",
                    m.ExternalId, m.CorrelationId);
                return;
            }

            // ⬇️ Actualización: compara valores y usa ExecuteUpdateAsync (no toca propiedades readonly)
            bool needsUpdate = entity.Name != m.Name
                               || entity.Price != m.Price
                               || entity.Currency != m.Currency;

            if (!needsUpdate)
            {
                _logger.LogInformation("UNCHANGED ⚪ Product {ExternalId} (CorrelationId {CorrelationId})",
                    m.ExternalId, m.CorrelationId);
                return;
            }

            // Ejecuta UPDATE directo en base de datos (EF Core 7/8)
            var affected = await _db.Products
                .Where(p => p.ExternalId == m.ExternalId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Name, m.Name)
                    .SetProperty(p => p.Price, m.Price)
                    .SetProperty(p => p.Currency, m.Currency)
                    .SetProperty(p => p.UpdatedAtUtc, DateTime.UtcNow),
                    ct);

            if (affected > 0)
            {
                _logger.LogInformation("UPDATE 🔄 Product {ExternalId} (CorrelationId {CorrelationId})",
                    m.ExternalId, m.CorrelationId);
            }
            else
            {
                _logger.LogWarning("⚠️ UPDATE no afectó filas para {ExternalId} (CorrelationId {CorrelationId})",
                    m.ExternalId, m.CorrelationId);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw e;
        }
       

        
    }
}
