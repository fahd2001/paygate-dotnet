using System;

namespace PaymentGatewayDemo.Models
{
    public class Transaction
    {
        public int Id { get; set; }

        public string TransactionId { get; set; } = string.Empty; // pi_xxx

        public decimal Amount { get; set; }
        public string Currency { get; set; } = "cad";

        public string Status { get; set; } = "created"; // created, succeeded, failed...

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }

        public string? LastWebhookEvent { get; set; }

        public string? RawPayload { get; set; }
    }
}

