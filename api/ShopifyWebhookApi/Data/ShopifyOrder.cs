public class ShopifyOrder
{
    public int Id { get; set; }
    public int OrderNumber { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
    public string? TotalPrice { get; set; }
    public string? CustomerFirstName { get; set; }
    public string? CustomerLastName { get; set; }
    public string? FinancialStatus { get; set; }
    public int ProductsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
