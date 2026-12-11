using System.ComponentModel.DataAnnotations;

namespace PaymentGatewayDemo.Models
{
    public class CreditCardPaymentRequest
    {
        [Required]
        [Range(0.01, 1000000)]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(10)]
        public string Currency { get; set; } = "cad";

        [Required]
        [StringLength(200)]
        public string Description { get; set; } = "Test payment";

        // Facultatif : email de l'utilisateur
        [EmailAddress]
        public string? Email { get; set; }
    }
}

