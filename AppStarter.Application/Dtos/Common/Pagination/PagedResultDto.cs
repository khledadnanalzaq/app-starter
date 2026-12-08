namespace AppStarter.Application.Dtos.Common.Pagination
{
    public class PagedResultDto<T>
    {
        public T Data { get; set; }
        public int TotalCount { get; set; }
    }
}
