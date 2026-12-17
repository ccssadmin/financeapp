namespace LoanManagement.Domain.Services;

public static class CustomerIdFormatter
{
    public static string FormatNext(IEnumerable<string> existingCustomerIds)
    {
        var maxNumber = 0;

        foreach (var id in existingCustomerIds)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var trimmed = id.Trim();
            if (trimmed.StartsWith("CUS", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(trimmed[3..], out var numericPart) &&
                numericPart > maxNumber)
            {
                maxNumber = numericPart;
            }
        }

        var next = maxNumber + 1;
        return next < 100 ? $"CUS{next:D2}" : $"CUS{next}";
    }

    public static string FormatNextLoanNo(IEnumerable<string> existingLoanNos)
    {
        var maxNumber = 0;

        foreach (var loanNo in existingLoanNos)
        {
            if (string.IsNullOrWhiteSpace(loanNo))
            {
                continue;
            }

            var trimmed = loanNo.Trim();
            if (trimmed.StartsWith("LN", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(trimmed[2..], out var numericPart) &&
                numericPart > maxNumber)
            {
                maxNumber = numericPart;
            }
        }

        var next = maxNumber + 1;
        return $"LN{next:D4}";
    }

    public static string FormatNextReceiptNo(IEnumerable<string> existingReceiptNos)
    {
        var maxNumber = 0;

        foreach (var receiptNo in existingReceiptNos)
        {
            if (string.IsNullOrWhiteSpace(receiptNo))
            {
                continue;
            }

            var trimmed = receiptNo.Trim();
            if (trimmed.StartsWith("REC", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(trimmed[3..], out var numericPart) &&
                numericPart > maxNumber)
            {
                maxNumber = numericPart;
            }
        }

        var next = maxNumber + 1;
        return $"REC{next:D4}";
    }
}
