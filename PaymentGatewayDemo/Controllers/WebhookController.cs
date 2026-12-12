using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Services;
using Stripe;
using System.IO;
using System.Threading.Tasks;

namespace PaymentGatewayDemo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WebhookController : ControllerBase
    {
        private readonly StripeSettings _stripeSettings;
        private readonly TransactionService _transactionService;

        public WebhookController(
            IOptions<StripeSettings> options,
            TransactionService transactionService)
        {
            _stripeSettings = options.Value;
            _transactionService = transactionService;
        }

        [HttpPost("stripe")]
        public async Task<IActionResult> StripeWebhook()
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

            var signatureHeader = Request.Headers["Stripe-Signature"];

            Event stripeEvent;

            try
            {
                stripeEvent = EventUtility.ConstructEvent(
                    json,
                    signatureHeader,
                    _stripeSettings.WebhookSecret
                );
            }
            catch
            {
                return BadRequest();
            }

            // Événements Stripe traités : paiement réussi ou échoué
            var intent = stripeEvent.Data.Object as PaymentIntent;
            if (intent != null && stripeEvent.Type == "payment_intent.succeeded")
            {
                await _transactionService.MarkSucceededAsync(intent.Id, stripeEvent.Type, json);
            }
            else if (intent != null && stripeEvent.Type == "payment_intent.payment_failed")
            {
                await _transactionService.MarkFailedAsync(intent.Id, stripeEvent.Type, json);
            }

            return Ok();
        }
    }
}


