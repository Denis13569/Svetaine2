namespace WindGuard.Api.Contracts;

public static class Paging
{
    public static readonly object Error = new {
        message = "page turi būti >= 1, pageSize turi būti nuo 1 iki 100."
    };

    public static bool Valid(int page, int pageSize) => page >= 1 && pageSize is >= 1 and <= 100;

    public static PagedResult<T> Create<T>(
        IReadOnlyList<T> items, int page, int pageSize, int total, string path)
    {
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var links = new Dictionary<string, ResourceLink> {
            ["self"] = new($"{path}?page={page}&pageSize={pageSize}")
        };
        if (page > 1) links["previous"] = new($"{path}?page={page - 1}&pageSize={pageSize}");
        if (page < totalPages) links["next"] = new($"{path}?page={page + 1}&pageSize={pageSize}");
        return new PagedResult<T>(items, page, pageSize, total, totalPages, links);
    }
}
