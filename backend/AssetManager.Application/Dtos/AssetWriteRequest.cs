namespace AssetManager.Application.Dtos
{
    public class AssetWriteRequest
    {
        public string AssetCode { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        public string Location { get; set; }

        public string Status { get; set; }
    }
}
