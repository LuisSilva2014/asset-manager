using System;

namespace AssetManager.Application.Dtos
{
    public class AuditEntryDto
    {
        public int Id { get; set; }

        public int AssetId { get; set; }

        public string Action { get; set; }

        public string ChangedBy { get; set; }

        public string Changes { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
