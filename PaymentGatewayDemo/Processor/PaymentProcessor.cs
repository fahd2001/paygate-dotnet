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
            string gatewayName = "Stripe",
            string? idempotencyKey = null)
        {
            // 1. Validation : montant positif et plafonné, devise prise en charge
            var error = PaymentRules.Validate(request.Amount, request.Currency);
            if (error != null)
            {
                return new PaymentResult
                {
                    Success = false,
                    Message = error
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
                    request.Description,
                    idempotencyKey);
            }
            catch (StripeException ex)
            {
                // Le détail reste dans les journaux : il peut contenir des informations sur le compte Stripe.
                _logger.LogError(ex, "Erreur Stripe");
                return new PaymentResult
                {
                    Success = false,
                    Message = "Le paiement a été refusé par la passerelle."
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
