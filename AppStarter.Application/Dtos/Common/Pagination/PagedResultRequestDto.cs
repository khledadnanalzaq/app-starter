namespace AppStarter.Application.Dtos.Common.Pagination
{
    public class PagedResultRequestDto<T>
    {
        public T SearchValue { get; set; }
        public string SortColumn { get; set; }
        public string SortColumnDirection { get; set; }
        public int Skip { get; set; }
        public int PageSize { get; set; }
    }
}
