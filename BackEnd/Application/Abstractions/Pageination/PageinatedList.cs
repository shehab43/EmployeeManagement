namespace Application.Abstractions.Pageination
{
    public class PageinatedList<T>(IList<T> items, int pageNumber,int pageSize , int count)
    {
        public IList<T> Items { get; private set; } = items;

        public int PageNumber { get; private set; } = pageNumber;
        public int PageCount => (int)Math.Ceiling(count/ (double)pageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < PageCount;

    }
}
