using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PaymentGatewayDemo.Data;
using PaymentGatewayDemo.Services;
using Xunit;

namespace PaymentGatewayDemo.Tests
{
    /// <summary>
    /// Tests sur une vraie base SQLite en mémoire : mêmes contraintes que la production
    /// (index unique sur TransactionId), sans fichier sur le disque.
    /// </summary>
    public sealed class TransactionServiceTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _db;
        private readonly TransactionService _service;

        public TransactionServiceTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
            _db = new AppDbContext(options);
            _db.Database.EnsureCreated();
            _service = new TransactionService(_db);
        }

        public void Dispose()
        {
            _db.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public async Task Enregistre_puis_confirme_une_transaction()
        {
            await _service.CreateAsync("pi_1", 25m, "cad", "requires_payment_method");
            await _service.MarkSucceededAsync("pi_1", "payment_intent.succeeded", "{}");

            var tx = await _db.Transactions.SingleAsync(t => t.TransactionId == "pi_1");
            Assert.Equal("succeeded", tx.Status);
            Assert.NotNull(tx.CompletedAt);
            Assert.Equal(25m, tx.Amount);
        }

        [Fact]
        public async Task Un_webhook_recu_deux_fois_ne_modifie_rien_la_deuxieme_fois()
        {
            await _service.CreateAsync("pi_2", 10m, "cad", "requires_payment_method");
            await _service.MarkSucceededAsync("pi_2", "payment_intent.succeeded", "premier");
            var first = (await _db.Transactions.SingleAsync(t => t.TransactionId == "pi_2")).CompletedAt;

            await _service.MarkSucceededAsync("pi_2", "payment_intent.succeeded", "doublon");

            var tx = await _db.Transactions.SingleAsync(t => t.TransactionId == "pi_2");
            Assert.Equal(first, tx.CompletedAt);
            Assert.Equal("premier", tx.RawPayload);
        }

        [Fact]
        public async Task Un_echec_est_enregistre_mais_ne_remplace_jamais_une_reussite()
        {
            await _service.CreateAsync("pi_3", 10m, "cad", "requires_payment_method");
            await _service.MarkFailedAsync("pi_3", "payment_intent.payment_failed");
            Assert.Equal("failed", (await _db.Transactions.SingleAsync(t => t.TransactionId == "pi_3")).Status);

            await _service.CreateAsync("pi_4", 10m, "cad", "requires_payment_method");
            await _service.MarkSucceededAsync("pi_4", "payment_intent.succeeded");
            await _service.MarkFailedAsync("pi_4", "payment_intent.payment_failed");
            Assert.Equal("succeeded", (await _db.Transactions.SingleAsync(t => t.TransactionId == "pi_4")).Status);
        }

        [Fact]
        public async Task ExistsAsync_detecte_une_transaction_deja_enregistree()
        {
            Assert.False(await _service.ExistsAsync("pi_6"));
            await _service.CreateAsync("pi_6", 10m, "cad", "created");
            Assert.True(await _service.ExistsAsync("pi_6"));
        }

        [Fact]
        public async Task L_identifiant_de_transaction_est_unique()
        {
            await _service.CreateAsync("pi_5", 10m, "cad", "created");
            await Assert.ThrowsAsync<DbUpdateException>(() => _service.CreateAsync("pi_5", 10m, "cad", "created"));
        }
    }
}
