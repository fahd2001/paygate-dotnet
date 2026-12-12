using PaymentGatewayDemo.Processor;
using Xunit;

namespace PaymentGatewayDemo.Tests
{
    public class PaymentRulesTests
    {
        [Theory]
        [InlineData("19.99", 1999)]
        [InlineData("10.005", 1001)] // arrondi, pas troncature
        [InlineData("0.01", 1)]
        [InlineData("1000000", 100000000)]
        public void ToMinorUnits_arrondit_au_cent(string amount, long expected)
        {
            Assert.Equal(expected, PaymentRules.ToMinorUnits(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
        }

        [Theory]
        [InlineData(0, "cad", "Montant invalide")]
        [InlineData(-5, "cad", "Montant invalide")]
        [InlineData(2_000_000, "cad", "Montant trop élevé")]
        [InlineData(10, "xyz", "Devise non prise en charge : xyz")]
        [InlineData(10, "", "Devise non prise en charge : ")]
        public void Validate_refuse_les_demandes_invalides(int amount, string currency, string expected)
        {
            Assert.Equal(expected, PaymentRules.Validate(amount, currency));
        }

        [Theory]
        [InlineData("cad")]
        [InlineData("USD")]
        [InlineData("Eur")]
        public void Validate_accepte_les_devises_prises_en_charge(string currency)
        {
            Assert.Null(PaymentRules.Validate(25m, currency));
        }
    }
}
