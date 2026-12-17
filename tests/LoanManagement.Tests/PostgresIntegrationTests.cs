using Dapper;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Infrastructure.Data;
using LoanManagement.Infrastructure.Repositories;
using Xunit;

namespace LoanManagement.Tests;

public sealed class PostgresIntegrationTests
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=loan_management_db;Username=postgres;Password=postgres";

    private static NpgsqlConnectionFactory CreateFactory() => new(ConnectionString);

    [Fact]
    public async Task EndToEnd_AllSixModules_WorkAgainstPostgreSql16()
    {
        var factory = CreateFactory();
        var nomineeRepo = new NomineeRepository(factory);
        var customerRepo = new CustomerRepository(factory);
        var planRepo = new PlanRepository(factory);
        var ledgerGroupRepo = new LedgerGroupRepository(factory);
        var ledgerMasterRepo = new LedgerMasterRepository(factory);
        var ledgerAccountRepo = new LedgerAccountRepository(factory);
        var loanRepo = new LoanRepository(factory);
        var receiptRepo = new ReceiptRepository(factory);
        var reportRepo = new ReportRepository(factory);

        var nomineeService = new NomineeService(nomineeRepo);
        var customerService = new CustomerService(customerRepo);
        var planService = new PlanService(planRepo);
        var ledgerAccountService = new LedgerAccountService(ledgerAccountRepo, ledgerGroupRepo, ledgerMasterRepo);
        var loanService = new LoanService(loanRepo, planRepo, customerRepo);
        var receiptService = new ReceiptService(receiptRepo, loanRepo);
        var reportService = new ReportService(reportRepo);

        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        long? createdNomineeId = null;
        long? createdCustomerId = null;
        long? createdPlanId = null;
        long? createdLedgerAccountId = null;
        string? autoCustomerLedgerName = null;
        long? createdDailyLoanId = null;
        long? createdWeeklyLoanId = null;

        try
        {
            // 1. Standard Ledger Group (sorted ascending) & Ledger Account CRUD
            var activeGroups = await ledgerAccountService.GetActiveGroupsAsync();
            Assert.Equal(23, activeGroups.Count);
            Assert.Equal(23, activeGroups.Select(g => g.GroupCode).Distinct().Count());
            Assert.Contains(activeGroups, g => g.GroupName == "Customer A/c");
            Assert.Equal(
                activeGroups.Select(g => g.GroupName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase),
                activeGroups.Select(g => g.GroupName));

            var cashGroup = Assert.Single(activeGroups, g => g.GroupCode == "G018" && g.GroupName == "Cash-in-Hand");

            var ledgerAccount = await ledgerAccountService.SaveAsync(new LedgerAccount
            {
                AccountName = $"TEST_CASH_{suffix}",
                LedgerGroupId = cashGroup.Id,
                OpeningBalance = 500000.00m,
                OpeningDate = new DateOnly(2026, 6, 5),
                IsActive = true
            });
            createdLedgerAccountId = ledgerAccount.Id;
            Assert.Equal("Cash-in-Hand", ledgerAccount.LedgerGroupName);
            Assert.Equal(500000.00m, ledgerAccount.OpeningBalance);

            var ledgerSearch = await ledgerAccountService.SearchAsync($"TEST_CASH_{suffix}");
            Assert.Single(ledgerSearch);

            // 2. Plans CRUD (verify Daily & Weekly seeded, plus Create/Update/Delete custom plan)
            var plans = await planService.GetAllAsync();
            var dailyPlan = Assert.Single(plans, p => p.Name == "Daily");
            var weeklyPlan = Assert.Single(plans, p => p.Name == "Weekly");
            Assert.Equal(0.0200m, dailyPlan.Roi);
            Assert.Equal(100, dailyPlan.Duration);
            Assert.Equal(10, weeklyPlan.Duration);

            var customPlan = await planService.SaveAsync(new Plan
            {
                Name = $"TEST_PLAN_{suffix}",
                Roi = 0.03m,
                Duration = 30
            });
            createdPlanId = customPlan.Id;
            customPlan.Duration = 45;
            var updatedPlan = await planService.SaveAsync(customPlan);
            Assert.Equal(45, updatedPlan.Duration);

            // 3. Nominee CRUD + Search (Name, Mobile, Address word)
            var nominee = await nomineeService.SaveAsync(new Nominee
            {
                Name = $"Saravanan_{suffix}",
                Age = 45,
                FatherHusband = "Manoharan",
                Mobile = "9885622014",
                Address = "61, Bazare Street, Saidapet -600010",
                Remarks = "Verified"
            });
            createdNomineeId = nominee.Id;

            Assert.Contains(await nomineeService.SearchAsync($"Saravanan_{suffix}"), n => n.Id == nominee.Id);
            Assert.Contains(await nomineeService.SearchAsync("9885622014"), n => n.Id == nominee.Id);
            Assert.Contains(await nomineeService.SearchAsync("Saidapet"), n => n.Id == nominee.Id);

            // 4. Customer CRUD + Auto CUS ID + Search + Selected Nominee FK
            var customer = await customerService.SaveAsync(new Customer
            {
                Name = $"Ramesh_{suffix}",
                DateOfBirth = new DateOnly(1990, 10, 2),
                Age = 36,
                FatherHusband = "Balaji",
                Mobile1 = "9840012345",
                Mobile2 = "9840012365",
                TempAddress = "65/32, Pillayar Kovil Street, Saidapet -600010",
                PermanentAddress = "90, North mada Street, Madurai -625001",
                NomineeId = nominee.Id,
                NomineeName = nominee.Name,
                Remarks = "He is capable to pay the Loan"
            });
            createdCustomerId = customer.Id;
            Assert.StartsWith("CUS", customer.CustomerId);
            Assert.Equal(nominee.Name, customer.NomineeName);
            Assert.Equal(nominee.Id, customer.NomineeId);

            // Nominee referenced by Customer cannot be deleted
            await Assert.ThrowsAsync<AppValidationException>(() => nomineeService.DeleteAsync(nominee.Id));

            // Customer creation automatically creates a Ledger Account under 'Customer A/c'
            autoCustomerLedgerName = $"{customer.CustomerId} - {customer.Name}";
            var autoCustomerLedgers = await ledgerAccountService.SearchAsync(autoCustomerLedgerName);
            var autoLedger = Assert.Single(autoCustomerLedgers, a => a.AccountName == autoCustomerLedgerName);
            Assert.Equal("Customer A/c", autoLedger.LedgerGroupName);

            // Search by Name, Mobile 1, Mobile 2, Temp/Permanent Address word
            Assert.Contains(await customerService.SearchAsync($"Ramesh_{suffix}"), c => c.Id == customer.Id);
            Assert.Contains(await customerService.SearchAsync("9840012345"), c => c.Id == customer.Id);
            Assert.Contains(await customerService.SearchAsync("9840012365"), c => c.Id == customer.Id);
            Assert.Contains(await customerService.SearchAsync("Madurai"), c => c.Id == customer.Id);
            Assert.Contains(await customerService.SearchAsync("Pillayar"), c => c.Id == customer.Id);

            var handoverAccounts = await ledgerAccountService.GetHandoverAccountsAsync();
            Assert.Contains(handoverAccounts, a => a.AccountName == "CASH");
            Assert.Contains(handoverAccounts, a => a.AccountName == "SBI Bank");
            var sbiAccount = handoverAccounts.First(a => a.AccountName == "SBI Bank");

            // 5. Loans Creation (Daily & Weekly Excel examples + Ledger Account handover)
            var dailyLoan = await loanService.CreateLoanAsync(new Loan
            {
                CustomerId = customer.Id,
                PlanId = dailyPlan.Id,
                LoanDate = new DateOnly(2026, 11, 24),
                LoanAmount = 10000m,
                Deduction = 1000m,
                DocCharges = 50m,
                Duration = 100,
                InstallmentAmount = 100m,
                HandoverMode = sbiAccount.AccountName,
                HandoverLedgerAccountId = sbiAccount.Id,
                Remarks = "UTR-123456789"
            });
            createdDailyLoanId = dailyLoan.Id;
            Assert.Equal(8950m, dailyLoan.CashHandover);
            Assert.Equal("SBI Bank", dailyLoan.HandoverMode);
            Assert.Equal("UTR-123456789", dailyLoan.Remarks);
            Assert.Equal(new DateOnly(2026, 11, 25), dailyLoan.FirstDueDate);
            var dailySchedule = await loanService.GetInstallmentsAsync(dailyLoan.Id);
            Assert.Equal(100, dailySchedule.Count);

            using (var checkConn = await factory.CreateOpenConnectionAsync())
            {
                var txCount = await checkConn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM ledger_transactions WHERE loan_id = @LoanId AND voucher_type = 'LOAN_DISBURSEMENT' AND debit_amount = 8950.00;",
                    new { LoanId = dailyLoan.Id });
                Assert.Equal(1, txCount);
            }

            var weeklyLoan = await loanService.CreateLoanAsync(new Loan
            {
                CustomerId = customer.Id,
                PlanId = weeklyPlan.Id,
                LoanDate = new DateOnly(2026, 11, 24),
                LoanAmount = 10000m,
                Deduction = 1000m,
                DocCharges = 100m,
                Duration = 10,
                InstallmentAmount = 1000m,
                HandoverMode = "BOTH",
                HandoverCashAmount = 4900m,
                HandoverGpayAmount = 4000m
            });
            createdWeeklyLoanId = weeklyLoan.Id;
            Assert.Equal(8900m, weeklyLoan.CashHandover);
            Assert.Equal(new DateOnly(2026, 12, 1), weeklyLoan.FirstDueDate);
            var weeklySchedule = await loanService.GetInstallmentsAsync(weeklyLoan.Id);
            Assert.Equal(10, weeklySchedule.Count);

            // 6. Receipts: Search by Loan No, Paid/Pending, CASH/GPAY/BOTH + Late Fee + Historical Snapshot
            var receiptCustomers = await receiptService.SearchCustomersAsync(weeklyLoan.LoanNo);
            Assert.Contains(receiptCustomers, c => c.Id == customer.Id);

            var receipt1 = await receiptService.RecordPaymentAsync(
                weeklyLoan.Id,
                new DateOnly(2026, 12, 1),
                "CASH",
                1000m,
                0m,
                0m,
                "First installment");
            Assert.Equal(0m, receipt1.PreviousPaidAmount);
            Assert.Equal(9000m, receipt1.BalanceAfterPayment);
            Assert.Equal("90, North mada Street, Madurai -625001", receipt1.ReceiptCustomerAddress);

            var receipt2 = await receiptService.RecordPaymentAsync(
                weeklyLoan.Id,
                new DateOnly(2026, 12, 9),
                "SPLIT",
                300m,
                400m,
                350m,
                50m,
                "Second installment + bank split + late fee");
            Assert.Equal(1000m, receipt2.PreviousPaidAmount);
            Assert.Equal(350m, receipt2.BankAmount);
            Assert.Equal(1000m, receipt2.InstallmentPaidAmount);
            Assert.Equal(50m, receipt2.LateFee);
            Assert.Equal(1050m, receipt2.TotalAmount);
            Assert.Equal(8000m, receipt2.BalanceAfterPayment);

            using (var checkConn = await factory.CreateOpenConnectionAsync())
            {
                var rxTxCount = await checkConn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM ledger_transactions WHERE receipt_id = @ReceiptId AND voucher_type = 'RECEIPT_COLLECTION';",
                    new { ReceiptId = receipt2.Id });
                Assert.Equal(3, rxTxCount); // CASH + GPAY + Bank collection rows
            }

            var summaries = await receiptService.GetCustomerLoanSummariesAsync(customer.Id);
            var weeklySummary = Assert.Single(summaries, s => s.LoanId == weeklyLoan.Id);
            Assert.Equal(2000m, weeklySummary.TotalPaidAmount);
            Assert.Equal(8000m, weeklySummary.PendingAmount);
            Assert.Equal(50m, weeklySummary.TotalLateFeePaid);

            // Update customer address and verify historical receipt1 retains original snapshot address
            customer.PermanentAddress = "NEW ADDRESS UPDATED";
            await customerService.SaveAsync(customer);
            var reloadedReceipt1 = await receiptService.GetReceiptByIdAsync(receipt1.Id);
            Assert.NotNull(reloadedReceipt1);
            Assert.Equal("90, North mada Street, Madurai -625001", reloadedReceipt1!.ReceiptCustomerAddress);

            // 7. Reports verification against PostgreSQL 16
            var collections = await reportService.GetCollectionsAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10), "ALL");
            Assert.Contains(collections, r => r.ReceiptNo == receipt1.ReceiptNo);
            Assert.Contains(collections, r => r.ReceiptNo == receipt2.ReceiptNo);

            var disbursements = await reportService.GetDisbursementsAsync(new DateOnly(2026, 11, 24), new DateOnly(2026, 11, 24));
            Assert.Contains(disbursements, d => d.LoanNo == weeklyLoan.LoanNo && d.CashHandover == 8900m);

            var pending = await reportService.GetPendingInstallmentsAsync(new DateOnly(2026, 12, 16), overdueOnly: true);
            Assert.Contains(pending, p => p.LoanNo == weeklyLoan.LoanNo && p.InstallmentNo == 3);

            var outstanding = await reportService.GetCustomerOutstandingAsync(weeklyLoan.LoanNo);
            var outRow = Assert.Single(outstanding, o => o.LoanNo == weeklyLoan.LoanNo);
            Assert.Equal(2000m, outRow.TotalPaidAmount);
            Assert.Equal(8000m, outRow.PendingAmount);

            var dayBookAll = await reportService.GetDayBookAsync(
                new DateOnly(2026, 11, 24),
                new DateOnly(2026, 12, 10),
                null,
                null);
            Assert.Contains(dayBookAll.Rows, r => r.LoanNo == dailyLoan.LoanNo && r.FromAccount == "SBI Bank" && r.DebitAmount == 8950m);
            Assert.Contains(dayBookAll.Rows, r => r.LoanNo == weeklyLoan.LoanNo && r.ToAccount == "GPAY" && r.CreditAmount == 400m);

            var dayBookSbi = await reportService.GetDayBookAsync(
                new DateOnly(2026, 11, 24),
                new DateOnly(2026, 12, 10),
                sbiAccount.LedgerGroupId,
                sbiAccount.Id);
            Assert.Contains(dayBookSbi.Rows, r => r.LoanNo == dailyLoan.LoanNo && r.FromAccount == "SBI Bank");

            // 8. Company Profile, Dashboard, Role Permissions, and Audit (created_by / updated_by)
            var currentUserService = new LoanManagement.Application.Interfaces.CurrentUserService();
            currentUserService.SetCurrentUser(new LoanManagement.Domain.Licensing.AppUser
            {
                Username = "admin",
                FullName = "Administrator",
                Role = "ADMIN"
            });

            var companyRepo = new CompanyRepository(factory, currentUserService);
            var company = await companyRepo.GetAsync();
            Assert.NotNull(company);
            Assert.False(string.IsNullOrWhiteSpace(company!.ShopName));

            var dashboardRepo = new DashboardRepository(factory);
            var dashboardService = new DashboardService(dashboardRepo);
            var dash = await dashboardService.GetSummaryAsync(new DateOnly(2026, 12, 10));
            Assert.True(dash.TotalCustomers >= 1);
            Assert.True(dash.TotalCollected >= 2000m);

            var userRepo = new UserRepository(factory, currentUserService);
            var userPerms = await userRepo.GetRolePermissionsAsync("USER");
            Assert.Contains(userPerms, p => p.ModuleKey == "Dashboard" && p.IsAllowed);
            Assert.Contains(userPerms, p => p.ModuleKey == "CompanyUsers" && !p.IsAllowed);

            using (var auditConn = await factory.CreateOpenConnectionAsync())
            {
                var customerCreator = await auditConn.ExecuteScalarAsync<string>(
                    "SELECT created_by FROM customers WHERE id = @Id;",
                    new { Id = customer.Id });
                Assert.False(string.IsNullOrWhiteSpace(customerCreator));
            }
        }
        finally
        {
            // Clean up all test rows in reverse foreign-key order
            using var conn = await factory.CreateOpenConnectionAsync();
            if (createdDailyLoanId.HasValue || createdWeeklyLoanId.HasValue)
            {
                var loanIds = new[] { createdDailyLoanId ?? 0, createdWeeklyLoanId ?? 0 }.Where(x => x > 0).ToArray();
                await conn.ExecuteAsync("DELETE FROM receipts WHERE loan_id = ANY(@Ids);", new { Ids = loanIds });
                await conn.ExecuteAsync("DELETE FROM loans WHERE id = ANY(@Ids);", new { Ids = loanIds });
            }
            if (createdCustomerId.HasValue)
            {
                await conn.ExecuteAsync("DELETE FROM customers WHERE id = @Id;", new { Id = createdCustomerId.Value });
            }
            if (createdNomineeId.HasValue)
            {
                await conn.ExecuteAsync("DELETE FROM nominees WHERE id = @Id;", new { Id = createdNomineeId.Value });
            }
            if (createdPlanId.HasValue)
            {
                await conn.ExecuteAsync("DELETE FROM plans WHERE id = @Id;", new { Id = createdPlanId.Value });
            }
            if (createdLedgerAccountId.HasValue)
            {
                await conn.ExecuteAsync("DELETE FROM ledger_account WHERE id = @Id;", new { Id = createdLedgerAccountId.Value });
            }
            if (!string.IsNullOrWhiteSpace(autoCustomerLedgerName))
            {
                await conn.ExecuteAsync("DELETE FROM ledger_account WHERE account_name = @Name;", new { Name = autoCustomerLedgerName });
            }
        }
    }
}
