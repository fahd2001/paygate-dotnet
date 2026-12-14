// Frontend de paiement : la clé publique vient du serveur (GET /api/config), jamais écrite en dur.
const form = document.getElementById("payment-form");
const messages = document.getElementById("messages");
const payButton = document.getElementById("pay");
const amountInput = document.getElementById("amount");
const currencySelect = document.getElementById("currency");
const emailInput = document.getElementById("email");

let stripe, cardElement, maxAmount = 1000000;
// Une clé d'idempotence par tentative : si la requête est renvoyée (double clic, réseau instable),
// le serveur et Stripe ne créent qu'un seul paiement. Elle change seulement après un paiement réussi.
let attemptKey = crypto.randomUUID();
// Changer le montant ou la devise, c'est une nouvelle tentative : Stripe refuserait une clé réutilisée
// avec des paramètres différents.
for (const field of [amountInput, currencySelect]) {
    field.addEventListener("change", () => { attemptKey = crypto.randomUUID(); });
}

function setMessage(text, kind = "") {
    messages.textContent = text;
    messages.className = kind;
}

/** Lit la réponse du serveur, même si ce n'est pas du JSON (ex. page d'erreur 500). */
async function readJson(response) {
    try {
        return await response.json();
    } catch {
        return {};
    }
}

/** Message lisible pour une réponse d'erreur d'ASP.NET (PaymentResult ou ValidationProblemDetails). */
function errorText(data, status) {
    if (data.message) return data.message;
    if (data.errors) return Object.values(data.errors).flat().join(" ");
    if (status >= 500) return "Le serveur est indisponible. Réessayez plus tard.";
    return "Demande refusée par le serveur.";
}

async function init() {
    try {
        const response = await fetch("/api/config");
        const config = await readJson(response);
        if (!response.ok || !config.publishableKey) throw new Error("config");
        stripe = Stripe(config.publishableKey);
        maxAmount = config.maxAmount ?? maxAmount;
        currencySelect.innerHTML = config.currencies
            .map((c) => `<option value="${c}"${c === "cad" ? " selected" : ""}>${c.toUpperCase()}</option>`)
            .join("");
        cardElement = stripe.elements().create("card");
        cardElement.mount("#card-element");
        payButton.disabled = false;
        payButton.textContent = "Payer";
    } catch {
        setMessage("Paiement indisponible : la clé publique Stripe n'est pas configurée sur le serveur.", "error");
        payButton.textContent = "Paiement indisponible";
    }
}

form.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (payButton.disabled) return;

    const amount = Number(amountInput.value);
    const currency = currencySelect.value;
    const email = emailInput.value.trim();

    if (!Number.isFinite(amount) || amount < 0.01 || amount > maxAmount) {
        setMessage(`Le montant doit être entre 0,01 et ${maxAmount.toLocaleString("fr-CA")}.`, "error");
        return;
    }
    if (email && !emailInput.checkValidity()) {
        setMessage("Adresse email invalide.", "error");
        return;
    }

    // Le bouton reste bloqué jusqu'à la fin : un double clic ne lance pas deux paiements.
    payButton.disabled = true;
    payButton.textContent = "Paiement en cours…";
    setMessage("Création du paiement…");

    try {
        // 1. Le serveur crée le PaymentIntent (montant validé et arrondi côté serveur).
        const response = await fetch("/api/payments/process?gateway=Stripe", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Idempotency-Key": attemptKey },
            body: JSON.stringify({ amount, currency, description: "Paiement PayGate", email: email || null }),
        });
        const data = await readJson(response);
        if (!response.ok || !data.success) {
            setMessage(errorText(data, response.status), "error");
            return;
        }

        // 2. Stripe confirme le paiement : les données de carte vont directement chez Stripe, jamais chez nous.
        setMessage("Confirmation du paiement avec Stripe…");
        const result = await stripe.confirmCardPayment(data.clientSecret, {
            payment_method: { card: cardElement, billing_details: email ? { email } : {} },
        });

        if (result.error) {
            setMessage("Paiement refusé : " + result.error.message, "error");
        } else if (result.paymentIntent.status === "succeeded") {
            setMessage(`Paiement réussi. Référence : ${result.paymentIntent.id}`, "success");
            form.reset();
            cardElement.clear();
            attemptKey = crypto.randomUUID(); // nouveau paiement = nouvelle clé
        } else {
            setMessage("Paiement en attente de confirmation (" + result.paymentIntent.status + ").");
        }
    } catch (err) {
        console.error(err);
        setMessage("Connexion au serveur impossible. Vérifiez votre réseau et réessayez.", "error");
    } finally {
        payButton.disabled = false;
        payButton.textContent = "Payer";
    }
});

init();
