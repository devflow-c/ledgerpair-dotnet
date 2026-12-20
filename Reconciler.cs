using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;

public record Entry(string Reference, string Currency, decimal Amount);
public record Finding(string Reference, string Status, Entry? Order, Entry? Payment,
                      decimal? Difference, int OrderCount, int PaymentCount);

public static class Reconciler
{
    // Reject malformed input before producing a partial reconciliation.
    public static IEnumerable<Entry> Parse(TextReader input)
    {
        using var parser = new TextFieldParser(input);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        string[] header = ["reference", "currency", "amount"];
        if (parser.ReadFields() is not { } fields || !fields.SequenceEqual(header))
            throw new InvalidDataException("Expected reference,currency,amount");

        while (!parser.EndOfData)
        {
            long line = parser.LineNumber;
            var row = parser.ReadFields();
            if (row is not { Length: 3 } ||
                !Regex.IsMatch(row[0], @"\A[A-Za-z0-9][A-Za-z0-9._/-]{0,79}\z") ||
                !Regex.IsMatch(row[1], @"\A[A-Z]{3}\z") ||
                !Regex.IsMatch(row[2], @"\A-?[0-9]{1,14}(\.[0-9]{1,2})?\z"))
                throw new InvalidDataException($"Invalid record at line {line}");
            yield return new(row[0], row[1], decimal.Parse(row[2], CultureInfo.InvariantCulture));
        }
    }

    public static IEnumerable<Finding> Compare(IEnumerable<Entry> orders, IEnumerable<Entry> payments)
    {
        var left = orders.ToLookup(x => x.Reference, StringComparer.Ordinal);
        var right = payments.ToLookup(x => x.Reference, StringComparer.Ordinal);
        var keys = left.Select(g => g.Key).Union(right.Select(g => g.Key), StringComparer.Ordinal);
        foreach (var key in keys.Order(StringComparer.Ordinal))
        {
            var a = left[key].ToArray();
            var b = right[key].ToArray();
            var order = a.Length == 1 ? a[0] : null;
            var payment = b.Length == 1 ? b[0] : null;
            decimal? difference = null;
            string status;
            if (a.Length > 1 || b.Length > 1) status = "duplicate";
            else if (order is null) status = "unknown_payment";
            else if (payment is null) status = "unpaid";
            else if (order.Currency != payment.Currency) status = "currency_mismatch";
            else
            {
                difference = payment.Amount - order.Amount;
                status = difference == 0 ? "matched" : "amount_mismatch";
            }
            yield return new(key, status, order, payment, difference, a.Length, b.Length);
        }
    }
}
