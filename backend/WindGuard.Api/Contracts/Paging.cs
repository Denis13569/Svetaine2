namespace WindGuard.Api.Contracts;

/// <summary>Shared validation and navigation links for GET collection operations.</summary>
public static class Paging
{
    public static readonly object Error = new
    {
        message = "page turi būti >= 1, pageSize nuo 1 iki 100; puslapio poslinkis negali viršyti int ribos."
    };

    public static bool Valid(int page, int pageSize) =>
        page >= 1 && pageSize is >= 1 and <= 100 &&
        (long)(page - 1) * pageSize <= int.MaxValue;

    public static PagedResult<T> Create<T>(
        IReadOnlyList<T> items, int page, int pageSize, int total, string path,
        string? search = null, string? status = null, string? priority = null)
    {
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        string PageUrl(int number)
        {
            var parameters = new List<string>
            {
                $"page={number}", $"pageSize={pageSize}"
            };
            if (!string.IsNullOrWhiteSpace(search))
                parameters.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(status))
                parameters.Add($"status={Uri.EscapeDataString(status)}");
            if (!string.IsNullOrWhiteSpace(priority))
                parameters.Add($"priority={Uri.EscapeDataString(priority)}");
            return path + "?" + string.Join("&", parameters);
        }

        var links = new Dictionary<string, ResourceLink>
        {
            ["self"] = new(PageUrl(page))
        };
        if (page > 1)
            links["previous"] = new(PageUrl(page - 1));
        if (page < totalPages)
            links["next"] = new(PageUrl(page + 1));

        return new PagedResult<T>(items, page, pageSize, total, totalPages, links);
    }
}
