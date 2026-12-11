using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentGatewayDemo.Contracts;
using PaymentGatewayDemo.Models;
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
            string description)
        {
            var options = new PaymentIntentCreateOptions
            {
                Amount = (long)(amount * 100), // Stripe travaille en cents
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
                var intent = await service.CreateAsync(options);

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
                    Message = $"Erreur Stripe : {ex.Message}",
                    Amount = amount,
                    Currency = currency
                };
            }
        }
    }
}
