using IntwoPulse.Application.Dtos;

namespace IntwoPulse.Application.Abstractions;

public interface ID365MetadataCache
{
    Task<IReadOnlyList<ProcurementCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<UnitOfMeasureDto>> GetUnitsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CurrencyDto>> GetCurrenciesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<VendorDto>> GetVendorsAsync(CancellationToken cancellationToken);
}
