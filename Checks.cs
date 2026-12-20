public static class Checks
{
    public static int Run()
    {
        var order = new Entry("A", "EUR", 10.01m);
        var cases = new (string Status, Entry[] Left, Entry[] Right, decimal? Delta)[]
        {
            ("matched", [order], [order], 0m),
            ("unpaid", [order], [], null),
            ("unknown_payment", [], [order], null),
            ("duplicate", [order,order], [order], null),
            ("duplicate", [order], [order,order], null),
            ("currency_mismatch", [order], [order with { Currency = "USD" }], null),
            ("amount_mismatch", [order], [order with { Amount = 10m }], -0.01m)
        };
        foreach (var test in cases)
        {
            var result = Reconciler.Compare(test.Left, test.Right).Single();
            if (result.Status != test.Status || result.Difference != test.Delta)
                throw new Exception($"Unexpected result {result}");
        }
        const string header = "reference,currency,amount\n";
        var sample = new StringReader(header + "\"A\",EUR,-10.01\n");
        if (Reconciler.Parse(sample).Single().Amount != -10.01m)
            throw new Exception("Quoted field or negative amount failed");
        foreach (var row in new[] { "A,USD,3.456", "A,USD,NaN", "A,,1", ",EUR,7" })
        {
            try
            {
                _ = Reconciler.Parse(new StringReader(header + row)).ToList();
                throw new Exception($"Accepted invalid row {row}");
            }
            catch (InvalidDataException) { }
        }
        Console.WriteLine("12 checks passed.");
        return 0;
    }
}
