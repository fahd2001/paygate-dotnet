using Microsoft.EntityFrameworkCore;
using PaymentGatewayDemo.Models;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace PaymentGatewayDemo.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Transaction> Transactions => Set<Transaction>();

        public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.TransactionId)
                .IsUnique();
        }
    }
}

