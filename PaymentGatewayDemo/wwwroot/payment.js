console.log("STRIPE PUBLIC KEY USED ");
console.log("pk_test_51SXXJPGvrNNgNDjPuMUj3wByUUKCLKMeYOJ7Oja2PlA3RcIjbxs5VwyjTUZp026THztThb3tKOCWZDZo3LVp7jvT00UAOAs6hN");



// Clé publique Stripe côté frontend

const stripe = Stripe("pk_test_51SXXJPGvrNNgNDjPuMUj3wByUUKCLKMeYOJ7Oja2PlA3RcIjbxs5VwyjTUZp026THztThb3tKOCWZDZo3LVp7jvT00UAOAs6hN"); // même que dans appsettings.json

const elements = stripe.elements();
const cardElement = elements.create("card");
cardElement.mount("#card-element");

const form = document.getElementById("payment-form");
const messages = document.getElementById("messages");

function setMessage(text) {
    messages.textContent = text;
}

form.addEventListener("submit", async (e) => {
    e.preventDefault();
    setMessage("Création du paiement...");

    const amountInput = document.getElementById("amount");
    const emailInput = document.getElementById("email");

    const amount = parseFloat(amountInput.value);
    const email = emailInput.value;

    try {
        // 1. Appel au backend pour créer le PaymentIntent
        const response = await fetch("/api/payments/process?gateway=Stripe", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                amount: amount,
                currency: "cad",
                description: "Test paiement",
                email: email
            })
        });

        const data = await response.json();

        if (!response.ok || !data.success) {
            setMessage("Erreur backend : " + (data.message || "Inconnue"));
            return;
        }

        const clientSecret = data.clientSecret;

        setMessage("Confirmation du paiement avec Stripe...");

        // 2. Confirmation du paiement côté Stripe
        const result = await stripe.confirmCardPayment(clientSecret, {
            payment_method: {
                card: cardElement,
                billing_details: {
                    email: email
                }
            }
        });

        if (result.error) {
            setMessage("Erreur Stripe : " + result.error.message);
        } else if (result.paymentIntent && result.paymentIntent.status === "succeeded") {
            setMessage("✅ Paiement réussi ! ID: " + result.paymentIntent.id);
            form.reset();
            cardElement.clear();
        } else {
            setMessage("Statut inattendu : " + result.paymentIntent.status);
        }
    } catch (err) {
        console.error(err);
        setMessage("Erreur JavaScript : " + err.message);
    }
});
