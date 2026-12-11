using System.Threading.Tasks;
using PaymentGatewayDemo.Models;

namespace PaymentGatewayDemo.Contracts
{
    public interface IPaymentGateway
    {
        string GatewayName { get; }

        Task<PaymentResult> ProcessAsync(
            decimal amount,
            string currency,
            string description);
    }
}

