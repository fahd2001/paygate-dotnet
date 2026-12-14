using Microsoft.Extensions.Logging.Abstractions;
using PaymentGatewayDemo.Contracts;
using PaymentGatewayDemo.Models;
using PaymentGatewayDemo.Processor;
using Xunit;

namespace PaymentGatewayDemo.Tests
{
    /// <summary>Fausse passerelle : enregistre les appels au lieu de contacter un vrai service.</summary>
    internal sealed class FakeGateway : IPaymentGateway
    {
        public FakeGateway(string name, Exception? failWith = null)
        {
            GatewayName = name;
            _failWith = failWith;
        }

        private readonly Exception? _failWith;
        public string GatewayName { get; }
        public int Calls { get; private set; }
        public string? LastIdempotencyKey { get; private set; }

        public Task<PaymentResult> ProcessAsync(decimal amount, string currency, string description, string? idempotencyKey = null)
        {
            Calls++;
            LastIdempotencyKey = idempotencyKey;
            if (_failWith != null) throw _failWith;
            return Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"{GatewayName}_tx",
                Amount = amount,
                Currency = currency
            });
        }
    }

    public class PaymentProcessorTests
    {
        private static PaymentProcessor Processor(params IPaymentGateway[] gateways) =>
            new PaymentProcessor(gateways, NullLogger<PaymentProcessor>.Instance);

        private static CreditCardPaymentRequest Request(decimal amount = 49.99m, string currency = "cad") =>
            new CreditCardPaymentRequest { Amount = amount, Currency = currency, Description = "Test" };

        [Fact]
        public async Task Choisit_la_passerelle_demandee_sans_tenir_compte_de_la_casse()
        {
            var stripe = new FakeGateway("Stripe");
            var paypal = new FakeGateway("PayPal");

            var result = await Processor(stripe, paypal).ProcessPaymentAsync(Request(), "paypal");

            Assert.True(result.Success);
            Assert.Equal("PayPal_tx", result.TransactionId);
            Assert.Equal(0, stripe.Calls);
            Assert.Equal(1, paypal.Calls);
        }

        [Fact]
        public async Task Transmet_la_cle_d_idempotence_a_la_passerelle()
        {
            var stripe = new FakeGateway("Stripe");

            await Processor(stripe).ProcessPaymentAsync(Request(), "Stripe", "tentative-123e4567");

            Assert.Equal("tentative-123e4567", stripe.LastIdempotencyKey);
        }

        [Fact]
        public async Task Refuse_une_passerelle_inconnue()
        {
            var result = await Processor(new FakeGateway("Stripe")).ProcessPaymentAsync(Request(), "Inconnue");

            Assert.False(result.Success);
            Assert.Contains("non trouvée", result.Message);
        }

        [Fact]
        public async Task N_appelle_pas_la_passerelle_si_la_demande_est_invalide()
        {
            var stripe = new FakeGateway("Stripe");
            var processor = Processor(stripe);

            Assert.False((await processor.ProcessPaymentAsync(Request(amount: 0))).Success);
            Assert.False((await processor.ProcessPaymentAsync(Request(currency: "btc"))).Success);
            Assert.Equal(0, stripe.Calls);
        }

        [Fact]
        public async Task Une_erreur_inattendue_ne_divulgue_aucun_detail()
        {
            var broken = new FakeGateway("Stripe", new InvalidOperationException("chaîne de connexion secrète"));

            var result = await Processor(broken).ProcessPaymentAsync(Request());

            Assert.False(result.Success);
            Assert.Equal("Erreur interne", result.Message);
            Assert.DoesNotContain("secrète", result.Message);
        }
    }
}
