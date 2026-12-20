using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

if (args is ["--test"]) return Checks.Run();
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run -- orders.csv payments.csv | --test");
    return 2;
}

try
{
    using var orders = File.OpenText(args[0]);
    using var payments = File.OpenText(args[1]);
    var rows = Reconciler.Compare(Reconciler.Parse(orders), Reconciler.Parse(payments)).ToArray();
    var report = new
    {
        totalReferences = rows.Length,
        counts = rows.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count()),
        exceptions = rows.Where(r => r.Status != "matched"),
        matched = rows.Where(r => r.Status == "matched").Select(r => r.Reference)
    };
    Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    }));
    return rows.All(r => r.Status == "matched") ? 0 : 1;
}
catch (Exception error) when (error is IOException or InvalidDataException
                              or MalformedLineException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
