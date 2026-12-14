using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Processor;

namespace PaymentGatewayDemo.Controllers
{
    /// <summary>
    /// Configuration publique pour le navigateur : la clé PUBLIQUE Stripe et les devises acceptées.
    /// La clé publique n'est plus écrite en dur dans payment.js : elle vient de la configuration du serveur.
    /// La clé secrète, elle, ne quitte jamais le serveur.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ConfigController : ControllerBase
    {
        private readonly StripeSettings _settings;

        public ConfigController(IOptions<StripeSettings> options)
        {
            _settings = options.Value;
        }

        // GET /api/config
        [HttpGet]
        public IActionResult Get() => Ok(new
        {
            publishableKey = _settings.PublishableKey,
            currencies = PaymentRules.SupportedCurrencies.OrderBy(c => c),
            maxAmount = PaymentRules.MaxAmount
        });
    }
}
