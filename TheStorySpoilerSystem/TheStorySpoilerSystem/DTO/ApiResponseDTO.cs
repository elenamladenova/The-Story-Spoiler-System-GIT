using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;


namespace TheStorySpoilerSystem.DTO
{
    internal class ApiResponseDTO
    {
        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName("StoryId")]
        public string? StoryId { get; set; }
    }
}
