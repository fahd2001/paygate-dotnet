using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentGatewayDemo.Contracts;
using PaymentGatewayDemo.Models;
using Stripe;

namespace PaymentGatewayDemo.Processor
{
    public class PaymentProcessor
    {
        private readonly IEnumerable<IPaymentGateway> _gateways;
        private readonly ILogger<PaymentProcessor> _logger;

        public PaymentProcessor(
            IEnumerable<IPaymentGateway> gateways,
            ILogger<PaymentProcessor> logger)
        {
            _gateways = gateways;
            _logger = logger;
        }

        public async Task<PaymentResult> ProcessPaymentAsync(
            CreditCardPaymentRequest request,
            string gatewayName = "Stripe")
        {
            // 1. Validation basique
            if (request.Amount <= 0)
            {
                return new PaymentResult
                {
                    Success = false,
                    Message = "Montant invalide"
                };
            }

            // 2. Choisir la passerelle
            var gateway = _gateways.FirstOrDefault(g =>
                g.GatewayName.Equals(gatewayName,
                    StringComparison.OrdinalIgnoreCase));

            if (gateway == null)
            {
                return new PaymentResult
                {
                    Success = false,
                    Message = $"Gateway '{gatewayName}' non trouvée"
                };
            }

            try
            {
                _logger.LogInformation("Traitement paiement via {Gateway}", gateway.GatewayName);

                // 3. Déléguer au service (StripeService)
                return await gateway.ProcessAsync(
                    request.Amount,
                    request.Currency,
                    request.Description);
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Erreur Stripe");
                return new PaymentResult
                {
                    Success = false,
                    Message = $"Erreur Stripe : {ex.Message}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue");
                return new PaymentResult
                {
                    Success = false,
                    Message = "Erreur interne"
                };
            }
        }
    }
}
