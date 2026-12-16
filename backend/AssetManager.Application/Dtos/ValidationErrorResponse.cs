using System.Collections.Generic;

namespace AssetManager.Application.Dtos
{
    public class ValidationErrorResponse
    {
        public string Message { get; set; }

        public Dictionary<string, string[]> Errors { get; set; }
    }
}
