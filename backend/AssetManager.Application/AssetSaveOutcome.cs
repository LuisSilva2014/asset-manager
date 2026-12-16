using AssetManager.Domain;

namespace AssetManager.Application
{
    public class AssetSaveOutcome
    {
        public Asset Asset { get; set; }

        public bool DuplicateCode { get; set; }

        public bool NotFound { get; set; }
    }
}
