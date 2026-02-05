using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ShopifyWebhookApi.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(AppDbContext context, ILogger<OrdersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET api/orders
        [HttpGet]
        public async Task<IActionResult> GetOrders(
            int page = 1,
            int pageSize = 20)
        {
            if (page <= 0) page = 1;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.Id);

            var totalCount = await query.CountAsync();

            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            var result = orders.Select(o => new ShopifyOrder
                        {
                            Id = o.Id,
                            OrderNumber = o.OrderNumber,
                            TotalPrice = o.TotalPrice,
                            CustomerFirstName = o.CustomerFirstName,
                            CustomerLastName = o.CustomerLastName,
                            FinancialStatus = o.FinancialStatus,
                            ProductsCount = o.ProductsCount,
                            CreatedAt = o.CreatedAt
                        }).ToList();

            return Ok(new
            {
                totalCount,
                page,
                pageSize,
                data = result
            });
        }

        [HttpGet("{id}/payload")]
        public async Task<IActionResult> GetPayload(long id)
        {
            var payload = await _context.Orders
                .Where(x => x.Id == id)
                .Select(x => x.PayloadJson)
                .FirstOrDefaultAsync();

            if (payload == null)
                return NotFound();

            return Content(payload, "application/json");
        }
    }
}
