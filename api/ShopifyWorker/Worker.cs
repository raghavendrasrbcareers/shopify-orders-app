namespace ShopifyWorker;
using Azure.Messaging.ServiceBus;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

public class Worker : BackgroundService
{
    private readonly ServiceBusProcessor _processor;
    private readonly IServiceScopeFactory _scopeFactory;

    public Worker(IConfiguration config, IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;

        var client = new ServiceBusClient(config["ServiceBus:ConnectionString"]);

        _processor = client.CreateProcessor(config["ServiceBus:QueueName"]);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor.ProcessMessageAsync += ProcessMessage;
        _processor.ProcessErrorAsync += ErrorHandler;
        await _processor.StartProcessingAsync(stoppingToken);
        Console.WriteLine("ExecuteAsync Completed");
    }

    private async Task ProcessMessage(ProcessMessageEventArgs args)
    {
        if(args.Message.ApplicationProperties["topic"].ToString()  == "orders/create")
        {
            await ProcessMessageForOrdersCreate(args); 
        }
        else if(args.Message.ApplicationProperties["topic"].ToString()  == "orders/update")
        {
            await ProcessMessageForOrdersUpdate(args); 
        }
    }

    private async Task ProcessMessageForOrdersCreate(ProcessMessageEventArgs args)
    {
        var body = args.Message.Body.ToString();

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var order = GetShopifyOrder(body);
        var exists = await db.Orders
            .AnyAsync(o => o.OrderNumber == order.OrderNumber);

        if(!exists)
        {
            db.Orders.Add(order);
            await db.SaveChangesAsync();
        }

        await args.CompleteMessageAsync(args.Message);
        Console.WriteLine("ProcessMessage Completed");
    }

    private async Task ProcessMessageForOrdersUpdate(ProcessMessageEventArgs args)
    {
        var body = args.Message.Body.ToString();

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var order = GetShopifyOrder(body);

        var lastOrder = await db.Orders
            .Where(o => o.OrderNumber == order.OrderNumber)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if(lastOrder?.PayloadJson != order.PayloadJson)
        {
            db.Orders.Add(order);
            await db.SaveChangesAsync();
        }
        await args.CompleteMessageAsync(args.Message);
        Console.WriteLine("ProcessMessage Completed");
    }

    private ShopifyOrder GetShopifyOrder(string json)
    {
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var lineItemCount = root.GetProperty("line_items");
        var customer = root.GetProperty("customer");
        var created_at = root.GetProperty("created_at");
        var order = new ShopifyOrder
        {
            OrderNumber = root.GetProperty("order_number").GetInt32(),
            PayloadJson = json,
            TotalPrice = root.GetProperty("total_price").GetString(),
            CustomerFirstName = GetStringSafe(customer, "first_name"),
            CustomerLastName = GetStringSafe(customer, "last_name"),
            FinancialStatus = root.GetProperty("financial_status").GetString(),
            ProductsCount = lineItemCount.ValueKind != JsonValueKind.Null ? lineItemCount.GetArrayLength() : 0,
            CreatedAt = created_at.ValueKind != JsonValueKind.Null ? root.GetProperty("created_at").GetDateTime() : DateTime.UtcNow
        };
        return order;
    }

    private Task ErrorHandler(ProcessErrorEventArgs args)
    {
        Console.WriteLine(args.Exception.ToString());
        return Task.CompletedTask;
    }

    private string? GetStringSafe(JsonElement parent, string propertyName)
{
    if (parent.TryGetProperty(propertyName, out var element) &&
        element.ValueKind != JsonValueKind.Null)
    {
        return element.GetString();
    }

    return null;
}
}

