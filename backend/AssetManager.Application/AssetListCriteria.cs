namespace AssetManager.Application
{
    public class AssetListCriteria
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public string Category { get; set; }

        public string Location { get; set; }

        public string Status { get; set; }

        public string Search { get; set; }
    }
}
