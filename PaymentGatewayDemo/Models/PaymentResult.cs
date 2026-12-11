namespace PaymentGatewayDemo.Models
{
    public class PaymentResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        // Stripe PaymentIntent ID
        public string? TransactionId { get; set; }

        // Client secret envoyé au frontend
        public string? ClientSecret { get; set; }

        public decimal Amount { get; set; }
        public string Currency { get; set; } = "cad";
    }
}
