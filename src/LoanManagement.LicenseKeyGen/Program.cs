using LoanManagement.Domain.Licensing;
using LoanManagement.LicenseKeyGen;

if (args.Length > 0)
{
    RunCli(args);
    return;
}

RunInteractive();

static void RunCli(string[] args)
{
    var command = args[0].Trim().ToLowerInvariant();
    switch (command)
    {
        case "create":
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: create \"<Customer Name>\" [years]");
                return;
            }
            var years = args.Length >= 3 && int.TryParse(args[2], out var y) ? y : 1;
            var (key, payload) = LicenseSigner.CreateLicense(args[1], years);
            PrintLicense(key, payload);
            break;
        }
        case "renew":
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: renew \"<Existing License Key>\" [years]");
                return;
            }
            var years = args.Length >= 3 && int.TryParse(args[2], out var y) ? y : 1;
            var (key, payload) = LicenseSigner.RenewLicense(args[1], years);
            PrintLicense(key, payload);
            break;
        }
        case "verify":
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: verify \"<License Key>\"");
                return;
            }
            VerifyAndPrint(args[1]);
            break;
        }
        default:
            Console.WriteLine("Commands: create | renew | verify");
            break;
    }
}

static void RunInteractive()
{
    Console.WriteLine("=================================================");
    Console.WriteLine("  Loan Management System - License Key Generator ");
    Console.WriteLine("=================================================");

    while (true)
    {
        Console.WriteLine();
        Console.WriteLine("1. Create New 1-Year License Key");
        Console.WriteLine("2. Renew Existing License Key (+1 Year)");
        Console.WriteLine("3. Verify / Inspect License Key");
        Console.WriteLine("0. Exit");
        Console.Write("Select option: ");

        var choice = Console.ReadLine()?.Trim();
        Console.WriteLine();

        try
        {
            switch (choice)
            {
                case "1":
                {
                    Console.Write("Customer / Company Name: ");
                    var customer = Console.ReadLine() ?? string.Empty;
                    Console.Write("Validity in Years (default 1): ");
                    var yearsInput = Console.ReadLine();
                    var years = int.TryParse(yearsInput, out var y) && y > 0 ? y : 1;
                    var (key, payload) = LicenseSigner.CreateLicense(customer, years);
                    PrintLicense(key, payload);
                    break;
                }
                case "2":
                {
                    Console.Write("Paste Existing License Key: ");
                    var existing = Console.ReadLine() ?? string.Empty;
                    Console.Write("Renewal Years (default 1): ");
                    var yearsInput = Console.ReadLine();
                    var years = int.TryParse(yearsInput, out var y) && y > 0 ? y : 1;
                    var (key, payload) = LicenseSigner.RenewLicense(existing, years);
                    PrintLicense(key, payload);
                    break;
                }
                case "3":
                {
                    Console.Write("Paste License Key: ");
                    var key = Console.ReadLine() ?? string.Empty;
                    VerifyAndPrint(key);
                    break;
                }
                case "0":
                    return;
                default:
                    Console.WriteLine("Invalid option.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}

static void PrintLicense(string key, LicensePayload payload)
{
    Console.WriteLine("--- LICENSE GENERATED ---");
    Console.WriteLine($"License ID : {payload.LicenseId}");
    Console.WriteLine($"Customer   : {payload.CustomerName}");
    Console.WriteLine($"Plan       : {payload.Plan}");
    Console.WriteLine($"Issued On  : {payload.IssuedAt:dd-MM-yyyy}");
    Console.WriteLine($"Expires On : {payload.ExpiresAt:dd-MM-yyyy}");
    Console.WriteLine();
    Console.WriteLine("LICENSE KEY (copy entire line):");
    Console.WriteLine(key);
    Console.WriteLine("-------------------------");
}

static void VerifyAndPrint(string key)
{
    if (!LicenseCrypto.TryVerifyAndParse(key, out var payload, out var error) || payload is null)
    {
        Console.WriteLine($"INVALID: {error}");
        return;
    }

    var today = DateOnly.FromDateTime(DateTime.Today);
    var daysLeft = payload.ExpiresAt.DayNumber - today.DayNumber;
    Console.WriteLine("--- VALID LICENSE ---");
    Console.WriteLine($"License ID : {payload.LicenseId}");
    Console.WriteLine($"Customer   : {payload.CustomerName}");
    Console.WriteLine($"Plan       : {payload.Plan}");
    Console.WriteLine($"Issued On  : {payload.IssuedAt:dd-MM-yyyy}");
    Console.WriteLine($"Expires On : {payload.ExpiresAt:dd-MM-yyyy}");
    Console.WriteLine($"Status     : {(daysLeft >= 0 ? $"ACTIVE ({daysLeft} day(s) remaining)" : "EXPIRED")}");
}
