using EfCore_Assignment4.Data;
using EfCore_Assignment4.Enums;
using EfCore_Assignment4.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCore_Assignment4
{
    internal class Program
    {
        static void Main(string[] args)
        {
            using var db = new BankDbContext();   

            while (true)
            {
                Console.Clear();
                ShowMenu();
                string? choice = Console.ReadLine()?.Trim();

                if (choice == "0")
                {
                    Console.WriteLine("\n  Goodbye!");
                    return;
                }

                try
                {
                    switch (choice)
                    {
                        case "1": AddCustomer(db); break;
                        case "2": OpenAccount(db); break;
                        case "3": UpdateAccountStatus(db); break;
                        case "4": RemoveAccountFromCustomer(db); break;
                        case "5": ListCustomers(db); break;
                        default: Error("Invalid choice, please pick from the menu."); break;
                    }
                }
                catch (DbUpdateException ex)
                {
                    Error("Database error: " + (ex.InnerException?.Message ?? ex.Message));
                }
                catch (Exception ex)
                {
                    Error("Unexpected error: " + ex.Message);
                }

                Pause();
            }
        }

        // ================= Menu =================
        static void ShowMenu()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("    National Bank - Management");
            Console.WriteLine("========================================");
            Console.WriteLine("  1) Add a new Customer");
            Console.WriteLine("  2) Open a new Account for a Customer");
            Console.WriteLine("  3) Update Account Status (Active / Closed)");
            Console.WriteLine("  4) Remove an Account from a Customer");
            Console.WriteLine("  5) List all Customers (with accounts)");
            Console.WriteLine("  0) Exit");
            Console.WriteLine("----------------------------------------");
            Console.Write("  Enter choice: ");
        }

        // ================= Option 1 =================
        static void AddCustomer(BankDbContext db)
        {
            Console.WriteLine("\n--- Add New Customer ---");
            string name = ReadNonEmpty("Full Name      : ", 100);
            string nationalId = ReadDigits("National ID    : ", 11, 14);

            if (db.Customers.Any(c => c.NationalId == nationalId))
            {
                Error("A customer with this National ID already exists.");
                return;
            }

            DateTime dob = ReadDate("Date of Birth  : (yyyy-MM-dd) ");
            string email = ReadEmail("Email          : ");
            string phone = ReadDigits("Phone          : ", 10, 15);
            string address = ReadNonEmpty("Address        : ", 200);
            CustomerType type = ReadEnum<CustomerType>("Customer Type:");

            var customer = new Customer
            {
                FullName = name,
                NationalId = nationalId,
                DateOfBirth = dob,
                Email = email,
                PhoneNumber = phone,
                Address = address,
                CustomerType = type
            };

            db.Customers.Add(customer);
            db.SaveChanges();
            Success($"Customer created successfully. CustomerId = {customer.Id}");
        }

        // ================= Option 2 =================
        static void OpenAccount(BankDbContext db)
        {
            Console.WriteLine("\n--- Open New Account ---");
            string accNo = ReadNonEmpty("Account Number : ", 20);
            AccountType accType = ReadEnum<AccountType>("Account Type:");
            string branchCode = ReadNonEmpty("Branch Code    : ", 20).ToUpper();
            int customerId = ReadInt("Customer Id    : ");
            OwnershipType role = ReadEnum<OwnershipType>("Ownership Role:");

            Info($"Validating branch '{branchCode}' and customer #{customerId}...");

            var branch = db.Branches.Find(branchCode);
            if (branch == null) { Error($"Branch '{branchCode}' does not exist."); return; }

            var customer = db.Customers.Find(customerId);
            if (customer == null) { Error($"Customer #{customerId} does not exist."); return; }

            var account = db.Accounts.Find(accNo);

            if (account == null)
            {
                account = new Account
                {
                    AccountNumber = accNo,
                    AccountType = accType,
                    BranchCode = branchCode,
                    CurrentBalance = 0m,
                    OpeningDate = DateTime.Now
                };
                db.Accounts.Add(account);
            }
            else
            {
             
                if (db.CustomerAccounts.Any(ca => ca.AccountNumber == accNo && ca.CustomerId == customerId))
                {
                    Error("This customer is already linked to this account.");
                    return;
                }
                if (role == OwnershipType.Primary &&
                    db.CustomerAccounts.Any(ca => ca.AccountNumber == accNo && ca.OwnershipType == OwnershipType.Primary))
                {
                    Error("This account already has a Primary owner.");
                    return;
                }
            }

            db.CustomerAccounts.Add(new CustomerAccount
            {
                CustomerId = customerId,
                AccountNumber = accNo,
                OwnershipType = role,
                OwnershipStartDate = DateTime.Now,
                AccountStatus = AccountStatus.Active
            });

            db.SaveChanges();
            Success($"Account '{accNo}' created and linked to customer {customerId} as {role} owner.");
        }

        // ================= Option 3 =================
        static void UpdateAccountStatus(BankDbContext db)
        {
            Console.WriteLine("\n--- Update Account Status ---");
            string accNo = ReadNonEmpty("Account Number : ", 20);
            int customerId = ReadInt("Customer Id    : ");

            var link = db.CustomerAccounts.Find(customerId, accNo);  
            if (link == null) { Error("No link found between this customer and account."); return; }

            AccountStatus status = ReadEnum<AccountStatus>("New Status:");
            link.AccountStatus = status;
            db.SaveChanges();
            Success($"Status updated to {status}.");
        }

        // ================= Option 4 =================
        static void RemoveAccountFromCustomer(BankDbContext db)
        {
            Console.WriteLine("\n--- Remove Account From Customer ---");
            string accNo = ReadNonEmpty("Account Number : ", 20);
            int customerId = ReadInt("Customer Id    : ");

            var link = db.CustomerAccounts.Find(customerId, accNo);
            if (link == null) { Error("No link found between this customer and account."); return; }

            db.CustomerAccounts.Remove(link);
            db.SaveChanges();
            Success("Ownership link deleted.");

            bool hasOtherOwners = db.CustomerAccounts.Any(ca => ca.AccountNumber == accNo);
            if (hasOtherOwners) return;

           
            bool hasTransactions = db.Transactions.Any(t => t.AccountNumber == accNo);
            if (hasTransactions)
            {
                Info($"That was the last owner, but account '{accNo}' has transactions so it was kept.");
                return;
            }

            var account = db.Accounts.Find(accNo);
            if (account != null)
            {
                db.Accounts.Remove(account);
                db.SaveChanges();
                Info($"That was the last owner - account '{accNo}' was also removed.");
            }
        }

        // ================= Option 5 (Eager Loading) =================
        static void ListCustomers(BankDbContext db)
        {
            Console.WriteLine("\n--- All Customers ---\n");

            var customers = db.Customers
                .AsNoTracking()
                .Include(c => c.CustomerAccounts)
                    .ThenInclude(ca => ca.Account)
                        .ThenInclude(a => a.Branch)
                .OrderBy(c => c.Id)
                .ToList();

            if (customers.Count == 0)
            {
                Console.WriteLine("  (no customers)");
                return;
            }

            foreach (var c in customers)
            {
                Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");

                if (c.CustomerAccounts.Count == 0)
                {
                    Console.WriteLine("      (no accounts)");
                    continue;
                }

                foreach (var ca in c.CustomerAccounts)
                {
                    var a = ca.Account;
                    Console.WriteLine(
                        $"      {a.AccountNumber,-10} {a.AccountType,-9} Balance: {a.CurrentBalance,12:N2}   " +
                        $"{ca.OwnershipType,-8} {ca.AccountStatus,-7} @ {a.Branch.Name}");
                }
            }
        }

        // ================= Input Helpers =================
        static string ReadNonEmpty(string prompt, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string? s = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(s)) { Error("This field cannot be empty."); continue; }
                if (s.Length > maxLength) { Error($"Maximum length is {maxLength} characters."); continue; }
                return s;
            }
        }

        static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int n) && n > 0) return n;
                Error("Please enter a valid positive number.");
            }
        }

        static string ReadDigits(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? s = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(s) && s.All(char.IsDigit) && s.Length >= min && s.Length <= max)
                    return s;
                Error($"Digits only, between {min} and {max} digits.");
            }
        }

        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (DateTime.TryParseExact(Console.ReadLine()?.Trim(), "yyyy-MM-dd",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out DateTime d))
                {
                    if (d > DateTime.Today) { Error("Date of birth cannot be in the future."); continue; }
                    if (d < new DateTime(1900, 1, 1)) { Error("Date is too old."); continue; }
                    return d;
                }
                Error("Invalid date. Use the format yyyy-MM-dd.");
            }
        }

        static string ReadEmail(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? s = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(s) && s.Length <= 100 && s.Contains('@') && s.Contains('.')
                    && !s.StartsWith('@') && !s.EndsWith('.') && !s.Contains(' '))
                    return s;
                Error("Invalid email address.");
            }
        }

        static T ReadEnum<T>(string title) where T : struct, Enum
        {
            var values = Enum.GetValues<T>();
            while (true)
            {
                Console.WriteLine(title);
                for (int i = 0; i < values.Length; i++)
                    Console.WriteLine($"    {i + 1}) {values[i]}");
                Console.Write("  Choice: ");

                if (int.TryParse(Console.ReadLine(), out int n) && n >= 1 && n <= values.Length)
                    return values[n - 1];
                Error("Invalid choice, try again.");
            }
        }


        static void Success(string msg) => Print(msg, ConsoleColor.Green);
        static void Error(string msg) => Print(msg, ConsoleColor.Red);
        static void Info(string msg) => Print(msg, ConsoleColor.Cyan);

        static void Print(string msg, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(msg);
            Console.ResetColor();
        }

        static void Pause()
        {
            Console.WriteLine("\nPress any key to return to the menu...");
            Console.ReadKey(true);
        }
    }
}