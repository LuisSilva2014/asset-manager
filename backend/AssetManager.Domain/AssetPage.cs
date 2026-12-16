using System.Collections.Generic;

namespace AssetManager.Domain
{
    public class AssetPage
    {
        public List<Asset> Items { get; set; }

        public int TotalCount { get; set; }
    }
}
