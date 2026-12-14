# PayGate .NET — Passerelle de paiement avec webhooks Stripe

API ASP.NET Core 8 qui encaisse des paiements par carte via Stripe et confirme chaque transaction côté serveur grâce à un webhook signé.

[![CI](https://github.com/fahd2001/paygate-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/fahd2001/paygate-dotnet/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white)
![Stripe](https://img.shields.io/badge/Stripe-PaymentIntents-635BFF?logo=stripe&logoColor=white)
![SQLite](https://img.shields.io/badge/EF%20Core-SQLite-003B57?logo=sqlite&logoColor=white)

> Projet d'équipe (Fahd Mammou, Hicham El Mallouki, Leonel Wamba Nkam) — cours de programmation orientée objet, automne 2025.

**[▶ Essayer la démo en ligne](https://fahd2001.github.io/paygate-dotnet/)** · serveur, Stripe et webhook simulés dans le navigateur (`demo/index.html`) : carte acceptée ou refusée, double clic, webhook rejoué

## Le problème

Le navigateur ne suffit pas pour savoir qu'un paiement a réussi : l'onglet peut être fermé, le réseau peut couper. Ce projet confirme les paiements côté serveur et garde un historique indépendant de Stripe.

## Architecture

```
index.html + Stripe Elements
          │  (données de carte envoyées directement à Stripe)
          ▼
PaymentsController ──▶ PaymentProcessor ──▶ IPaymentGateway (StripeService)
                                     └────▶ TransactionService ──▶ EF Core / SQLite
Stripe ──(payment_intent.succeeded, signé)──▶ WebhookController ──▶ TransactionService
```

- **Architecture en couches** : contrôleurs → logique métier → services
- **IPaymentGateway** : le fournisseur de paiement est interchangeable (injection de dépendances)
- **Webhook signé** : toute requête dont la signature `Stripe-Signature` est invalide est rejetée
- **Historique** : montant, devise, statut, dates, dernier événement et payload brut

## Lancer le projet

Prérequis : SDK .NET 8, compte Stripe en mode test, [Stripe CLI](https://docs.stripe.com/stripe-cli).

Les clés ne sont **pas** dans le dépôt. Enregistre-les avec les user-secrets de .NET :

```bash
cd PaymentGatewayDemo
dotnet user-secrets init
dotnet user-secrets set "Stripe:PublishableKey" "pk_test_..."
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."

dotnet ef database update
dotnet run
```

Dans un second terminal, relaie les webhooks vers l'API locale (le `whsec_...` affiché est la valeur de `Stripe:WebhookSecret`) :

```bash
stripe listen --forward-to https://localhost:7281/api/webhook/stripe
```

Carte de test : `4242 4242 4242 4242`. Swagger est disponible sur `/swagger` en développement.

## Fiabilité et tests

Après le cours, j'ai repris le projet pour le rendre plus robuste :

- **Montants arrondis au cent** : la conversion en cents arrondit au lieu de tronquer (`PaymentRules.ToMinorUnits`).
- **Validation centralisée** (`PaymentRules.Validate`) : montant positif et plafonné, devises prises en charge (CAD, USD,
  EUR). Une demande invalide n'atteint jamais Stripe.
- **Webhooks idempotents** : Stripe peut envoyer le même événement plusieurs fois ; le second envoi ne modifie rien.
  Les paiements échoués (`payment_intent.payment_failed`) sont enregistrés, et un paiement réussi ne repasse jamais en
  échec si les événements arrivent dans le désordre.
- **Aucune fuite d'information** : les messages d'erreur de Stripe restent dans les journaux du serveur.
- **Pas de double paiement** : le bouton « Payer » restait actif pendant le paiement, donc un double clic créait deux
  paiements. Il est maintenant bloqué, et chaque tentative porte une **clé d'idempotence** (en-tête
  `Idempotency-Key`) transmise à Stripe : la même tentative ne crée jamais deux PaymentIntent.
- **Clé publique servie par l'API** (`GET /api/config`) au lieu d'être écrite en dur (et affichée dans la console)
  dans `payment.js`, avec la liste des devises acceptées.
- **Frontend plus robuste** : messages lisibles pour les erreurs de validation d'ASP.NET, réponse non JSON gérée,
  choix de la devise.
- **22 tests xUnit** (`PaymentGatewayDemo.Tests`) : règles de montant et de devise, choix de la passerelle et
  transmission de la clé d'idempotence avec une fausse passerelle, et service de transactions sur une vraie base
  SQLite en mémoire.
- **Intégration continue** (GitHub Actions) : build et tests à chaque `push`.

```bash
dotnet test
```

Ces améliorations ont été faites avec l'assistance de l'IA (Claude, d'Anthropic).

## Pistes d'amélioration

- Second fournisseur (PayPal) derrière `IPaymentGateway`
- Image Docker et déploiement infonuagique
