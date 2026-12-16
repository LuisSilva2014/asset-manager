using System.Collections.Generic;
using AssetManager.Application.Dtos;

namespace AssetManager.Application
{
    public class AssetSaveResult
    {
        public AssetDto Asset { get; set; }

        public Dictionary<string, string[]> Errors { get; set; }

        public bool NotFound { get; set; }

        public bool Conflict { get; set; }
    }
}
