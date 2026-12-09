using System;
using System.Collections.Generic;
using System.Text;
using EfCore_Assignment4.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCore_Assignment4.Data
{
    public class BankDbContext : DbContext
    {
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Manager> Managers { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<CustomerAccount> CustomerAccounts { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(
                "Server=.;Database=NationalBankDb;Trusted_Connection=True;TrustServerCertificate=True;");
        }

        
            protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<Branch>(B =>
            {
                B.HasKey(b => b.Code);
                B.Property(b => b.Code).HasMaxLength(20);
                B.Property(b => b.Name).IsRequired().HasMaxLength(100);
                B.Property(b => b.Address).IsRequired().HasMaxLength(200);
                B.Property(b => b.PhoneNumber).IsRequired().HasMaxLength(20);
            });

            modelBuilder.Entity<Manager>(M =>
            {
                M.Property(m => m.FullName).IsRequired().HasMaxLength(100);
                M.Property(m => m.Email).IsRequired().HasMaxLength(100);
                M.Property(m => m.PhoneNumber).IsRequired().HasMaxLength(20);

                M.HasOne(m => m.Branch)
                 .WithOne(b => b.Manager)
                 .HasForeignKey<Manager>(m => m.BranchCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });

        
            modelBuilder.Entity<Customer>(C =>
            {
                C.Property(c => c.FullName).IsRequired().HasMaxLength(100);
                C.Property(c => c.Email).IsRequired().HasMaxLength(100);
                C.Property(c => c.PhoneNumber).IsRequired().HasMaxLength(20);
                C.Property(c => c.Address).IsRequired().HasMaxLength(200);
                C.Property(c => c.NationalId).IsRequired().HasMaxLength(14);
                C.HasIndex(c => c.NationalId).IsUnique();
                C.Property(c => c.CustomerType).HasConversion<string>().HasMaxLength(20);
            });

       
            modelBuilder.Entity<Account>(A =>
            {
                A.HasKey(a => a.AccountNumber);
                A.Property(a => a.AccountNumber).HasMaxLength(20);
                A.Property(a => a.CurrentBalance).HasPrecision(18, 2);
                A.Property(a => a.AccountType).HasConversion<string>().HasMaxLength(20);

                A.HasOne(a => a.Branch)
                 .WithMany(b => b.Accounts)
                 .HasForeignKey(a => a.BranchCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });

   
            modelBuilder.Entity<Transaction>(T =>
            {
                T.HasKey(t => t.TransactionNumber);
                T.Property(t => t.TransactionNumber).HasMaxLength(30);
                T.Property(t => t.Amount).HasPrecision(18, 2);
                T.Property(t => t.Note).HasMaxLength(500);
                T.Property(t => t.TransactionType).HasConversion<string>().HasMaxLength(20);

                T.HasOne(t => t.Account)
                 .WithMany(a => a.Transactions)
                 .HasForeignKey(t => t.AccountNumber)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CustomerAccount>(CA =>
            {
                CA.HasKey(ca => new { ca.CustomerId, ca.AccountNumber });
                CA.Property(ca => ca.OwnershipType).HasConversion<string>().HasMaxLength(20);
                CA.Property(ca => ca.AccountStatus).HasConversion<string>().HasMaxLength(20);

                CA.HasOne(ca => ca.Customer)
                  .WithMany(c => c.CustomerAccounts)
                  .HasForeignKey(ca => ca.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade);

                CA.HasOne(ca => ca.Account)
                  .WithMany(a => a.CustomerAccounts)
                  .HasForeignKey(ca => ca.AccountNumber)
                  .OnDelete(DeleteBehavior.Cascade);
            });
            // ---------- Seeding ----------
            modelBuilder.Entity<Branch>().HasData(
                new Branch { Code = "CAI-01", Name = "Cairo Main Branch", Address = "Downtown, Cairo", PhoneNumber = "0225551234" },
                new Branch { Code = "ALX-01", Name = "Alexandria Branch", Address = "Corniche, Alexandria", PhoneNumber = "0345556789" }
            );

            modelBuilder.Entity<Manager>().HasData(
                new Manager { Id = 1, FullName = "Khaled Hassan", Email = "khaled@nationalbank.com", PhoneNumber = "01011112222", HireDate = new DateTime(2018, 3, 1), BranchCode = "CAI-01" },
                new Manager { Id = 2, FullName = "Sara Mostafa", Email = "sara@nationalbank.com", PhoneNumber = "01233334444", HireDate = new DateTime(2020, 7, 15), BranchCode = "ALX-01" }
            );
        }
    }
    }
