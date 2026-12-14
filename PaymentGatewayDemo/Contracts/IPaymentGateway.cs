using System.Threading.Tasks;
using PaymentGatewayDemo.Models;

namespace PaymentGatewayDemo.Contracts
{
    public interface IPaymentGateway
    {
        string GatewayName { get; }

        /// <param name="idempotencyKey">
        /// Identifiant unique de la tentative de paiement, fourni par le client.
        /// Deux appels avec la même clé ne créent qu'un seul paiement (double clic, réseau instable).
        /// </param>
        Task<PaymentResult> ProcessAsync(
            decimal amount,
            string currency,
            string description,
            string? idempotencyKey = null);
    }
}

