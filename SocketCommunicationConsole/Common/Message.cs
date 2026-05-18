using System;
using System.Text.Json.Serialization;

namespace SocketCommunication.Common
{
    [Serializable]
    public class Message
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [JsonPropertyName("sender")]
        public string Sender { get; set; } = "";

        [JsonPropertyName("content")]
        public string Content { get; set; } = "";

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.Now;

        [JsonPropertyName("messageType")]
        public MessageType MessageType { get; set; }
    }

    public enum MessageType
    {
        Text,
        GameMove,
        GameReset,
        Status
    }
}
