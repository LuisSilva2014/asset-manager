using System;

namespace AssetManager.Application.Dtos
{
    public class AssetDto
    {
        public int Id { get; set; }

        public string AssetCode { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        public string Location { get; set; }

        public string Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
