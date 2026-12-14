using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentGatewayDemo.Contracts;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Processor;
using Stripe;

namespace PaymentGatewayDemo.Services
{
    public class StripeService : IPaymentGateway
    {
        public string GatewayName => "Stripe";

        private readonly StripeSettings _settings;
        private readonly TransactionService _transactionService;
        private readonly ILogger<StripeService> _logger;

        public StripeService(
            IOptions<StripeSettings> options,
            TransactionService transactionService,
            ILogger<StripeService> logger)
        {
            _settings = options.Value;
            _transactionService = transactionService;
            _logger = logger;

            StripeConfiguration.ApiKey = _settings.SecretKey;
        }

        public async Task<PaymentResult> ProcessAsync(
            decimal amount,
            string currency,
            string description,
            string? idempotencyKey = null)
        {
            var options = new PaymentIntentCreateOptions
            {
                Amount = PaymentRules.ToMinorUnits(amount), // Stripe travaille en cents, arrondis
                Currency = currency.ToLower(),
                Description = description,
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true
                }
            };

            var service = new PaymentIntentService();

            try
            {
                // Avec la même clé d'idempotence, Stripe renvoie le PaymentIntent déjà créé au lieu d'en créer un second.
                var requestOptions = string.IsNullOrWhiteSpace(idempotencyKey)
                    ? null
                    : new RequestOptions { IdempotencyKey = idempotencyKey };
                var intent = await service.CreateAsync(options, requestOptions);

                // Un rejeu renvoie le même PaymentIntent : on ne l'enregistre qu'une fois.
                if (await _transactionService.ExistsAsync(intent.Id))
                {
                    return new PaymentResult
                    {
                        Success = true,
                        Message = "PaymentIntent déjà créé pour cette tentative",
                        TransactionId = intent.Id,
                        ClientSecret = intent.ClientSecret,
                        Amount = amount,
                        Currency = currency
                    };
                }

                await _transactionService.CreateAsync(
                    intent.Id,
                    amount,
                    currency,
                    intent.Status);

                return new PaymentResult
                {
                    Success = true,
                    Message = "PaymentIntent créé",
                    TransactionId = intent.Id,
                    ClientSecret = intent.ClientSecret,
                    Amount = amount,
                    Currency = currency
                };
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Erreur Stripe");
                return new PaymentResult
                {
                    Success = false,
                    Message = "Le paiement a été refusé par la passerelle.",
                    Amount = amount,
                    Currency = currency
                };
            }
        }
    }
}
