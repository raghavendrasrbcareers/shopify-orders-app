    using Microsoft.AspNetCore.Mvc;
    using System.Security.Cryptography;
    using System.Text;
    using Microsoft.EntityFrameworkCore;

    [ApiController]
    [Route("api/shopify/webhooks")]
    public class ShopifyWebhookController : ControllerBase
    {
        private readonly AppDbContext _dbContext;
        private readonly ServiceBusPublisher _publisher;

        public ShopifyWebhookController(ServiceBusPublisher publisher, AppDbContext dbContext)
        {
            _publisher = publisher;
            _dbContext = dbContext;
        }

        [HttpPost("orders-create")]
        public async Task<IActionResult> OrdersCreate()
        {
            await SendMessageAsync(Request, "orders/create");

            return Ok();
        }

        [HttpPost("orders-update")]
        public async Task<IActionResult> OrdersUpdate()
        {
            await SendMessageAsync(Request, "orders/update");

            return Ok();
        }

        private async Task<IActionResult> SendMessageAsync(HttpRequest request, string topic)
        {
            var webhookId = Request.Headers["X-Shopify-Webhook-Id"].ToString();
            if (string.IsNullOrEmpty(webhookId))
                return BadRequest("Missing webhook id");
            
            try
            {
                _dbContext.WebhookLogs.Add(new WebhookLog { WebhookId = webhookId });
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Ok("Duplicate webhook ignored");
            }
                        
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();

            request.Body.Position = 0;
            
            if (!VerifyShopifyHmac(request.Headers, body))
                return Unauthorized();
            
            // push to Service Bus
            await _publisher.SendMessageAsync(body, topic);

            return Ok();
        }

        private bool VerifyShopifyHmac(IHeaderDictionary headers, string body)
        {
            //var secret = Environment.GetEnvironmentVariable("SHOPIFY_WEBHOOK_SECRET");
            var secret = "9fc93bb969f5f5d9184878519332eb3b69549e3c2f2910c217e4c7f94a067cad";
            var hmacHeader = headers["X-Shopify-Hmac-Sha256"].ToString();

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
            var calculated = Convert.ToBase64String(hash);

            return calculated == hmacHeader;
        }
    }
