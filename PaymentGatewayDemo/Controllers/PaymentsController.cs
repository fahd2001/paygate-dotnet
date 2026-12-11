using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Processor;

namespace PaymentGatewayDemo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentProcessor _processor;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(
            PaymentProcessor processor,
            ILogger<PaymentsController> logger)
        {
            _processor = processor;
            _logger = logger;
        }

        // POST /api/payments/process?gateway=Stripe
        [HttpPost("process")]
        public async Task<IActionResult> ProcessPayment(
            [FromBody] CreditCardPaymentRequest request,
            [FromQuery] string gateway = "Stripe")
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Requête paiement reçue: {Amount} {Currency}",
                request.Amount, request.Currency);

            var result = await _processor.ProcessPaymentAsync(request, gateway);

            if (result.Success)
                return Ok(result);

            return BadRequest(result);
        }
    }
}

