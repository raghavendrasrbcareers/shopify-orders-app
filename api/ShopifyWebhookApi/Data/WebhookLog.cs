public class WebhookLog
{
    public int Id { get; set; }
    public required string WebhookId { get; set; }= string.Empty;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}
