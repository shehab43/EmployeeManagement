using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions.Pageination;

public class PageinatedList<T>(IList<T> items, int pageNumber, int pageSize, int count)
{
    public IList<T> Items { get; private set; } = items;
    public int PageNumber { get; private set; } = pageNumber;
    public int PageCount => (int)Math.Ceiling(count / (double)pageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < PageCount;

    public static async Task<PageinatedList<T>> CreateAsync(IQueryable<T> source, int pageSize,
        int pageNumber, CancellationToken cancellationToken = default)
    {
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");
        if (pageNumber <= 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), "Page number must be greater than zero.");
        var count = await source.CountAsync(cancellationToken);
        var items = await source.Skip(checked((pageNumber - 1) * pageSize)).Take(pageSize).ToListAsync(cancellationToken);
        return new PageinatedList<T>(items, pageNumber, pageSize, count);
    }
}
