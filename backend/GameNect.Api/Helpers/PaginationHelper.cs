using GameNect.Api.Models.Enums;

namespace GameNect.Api.Helpers;

public static class PaginationHelper
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public static int GetOffset(int page, int pageSize)
    {
        // Calcolo di quanti sono gli elementi necessari da saltare e per raggiungere la pagina richiesta
        var offset = ((long)page - 1) * pageSize;

        // Validazione dei parametri, il risultato non deve superare limite massimo
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize || offset > int.MaxValue)
            throw new ApiException(ExceptionError.BadRequest, "Parametri di paginazione non validi.");

        return (int)offset;
    }

    // Creazione della risposta finale
    public static PaginatedResponse<T> CreateResponse<T>(
        List<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PaginatedResponse<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        };
    }
}