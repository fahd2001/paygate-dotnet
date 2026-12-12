namespace PaymentGatewayDemo.Processor
{
    /// <summary>
    /// Règles de validation et de conversion des montants, regroupées dans une classe statique
    /// sans dépendance : faciles à tester et identiques pour toutes les passerelles.
    /// </summary>
    public static class PaymentRules
    {
        public const decimal MaxAmount = 1_000_000m;

        public static readonly IReadOnlySet<string> SupportedCurrencies =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cad", "usd", "eur" };

        /// <summary>
        /// Convertit un montant en cents, arrondi au cent le plus proche.
        /// Un simple cast (long)(montant * 100) tronquerait : 10,005 $ deviendrait 1000 cents au lieu de 1001.
        /// </summary>
        public static long ToMinorUnits(decimal amount) =>
            (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

        /// <summary>Renvoie un message d'erreur, ou null si la demande est valide.</summary>
        public static string? Validate(decimal amount, string? currency)
        {
            if (amount <= 0) return "Montant invalide";
            if (amount > MaxAmount) return "Montant trop élevé";
            if (string.IsNullOrWhiteSpace(currency) || !SupportedCurrencies.Contains(currency))
                return $"Devise non prise en charge : {currency}";
            return null;
        }
    }
}
