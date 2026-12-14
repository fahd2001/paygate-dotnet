using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PaymentGatewayDemo.Data;
using PaymentGatewayDemo.Models;

namespace PaymentGatewayDemo.Services
{
    public class TransactionService
    {
        private readonly AppDbContext _dbContext;

        public TransactionService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<bool> ExistsAsync(string transactionId) =>
            _dbContext.Transactions.AnyAsync(t => t.TransactionId == transactionId);

        public async Task<Transaction> CreateAsync(
            string transactionId,
            decimal amount,
            string currency,
            string status)
        {
            var tx = new Transaction
            {
                TransactionId = transactionId,
                Amount = amount,
                Currency = currency,
                Status = status,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Transactions.Add(tx);
            await _dbContext.SaveChangesAsync();
            return tx;
        }

        public async Task MarkSucceededAsync(
            string transactionId,
            string webhookEvent,
            string? rawPayload = null)
        {
            var tx = await _dbContext.Transactions
                .FirstOrDefaultAsync(t => t.TransactionId == transactionId);

            if (tx == null)
            {
                // Si pas trouvé, on le crée quand même (utile en cas de bug)
                tx = new Transaction
                {
                    TransactionId = transactionId,
                    Status = "succeeded",
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.Transactions.Add(tx);
            }
            else if (tx.Status == "succeeded")
            {
                // Stripe peut renvoyer le même événement plusieurs fois : on ne modifie rien la deuxième fois.
                return;
            }

            tx.Status = "succeeded";
            tx.CompletedAt = DateTime.UtcNow;
            tx.LastWebhookEvent = webhookEvent;
            tx.RawPayload = rawPayload;

            await _dbContext.SaveChangesAsync();
        }

        public async Task MarkFailedAsync(
            string transactionId,
            string webhookEvent,
            string? rawPayload = null)
        {
            var tx = await _dbContext.Transactions
                .FirstOrDefaultAsync(t => t.TransactionId == transactionId);

            // Un paiement déjà réussi ne repasse jamais en échec (événements reçus dans le désordre).
            if (tx == null || tx.Status == "succeeded")
            {
                return;
            }

            tx.Status = "failed";
            tx.CompletedAt = DateTime.UtcNow;
            tx.LastWebhookEvent = webhookEvent;
            tx.RawPayload = rawPayload;

            await _dbContext.SaveChangesAsync();
        }
    }
}
