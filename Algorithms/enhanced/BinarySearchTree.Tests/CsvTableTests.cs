using System.Diagnostics;
using Xunit;

public sealed class CsvTableTests : IDisposable
{
    // Temporary directory for test CSV files.
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString());

    // Constructor to create the temporary directory for test CSV files.
    public CsvTableTests() => Directory.CreateDirectory(_directory);


    // Tests for the CsvTable class, covering loading, sorting, finding, and removing records.
    [Fact]
    public void IntegerKeys_SortNumericallyAndSupportDuplicatesAndRemoval()
    {
        string path = WriteCsv("Name,Count\nTen,10\nTwo,2\nAgain,2\n");
        CsvTable table = CsvTable.Load(new CsvSettings(path, "Count", CsvKeyType.Integer));

        Assert.Equal(new[] { "Two", "Again", "Ten" }, table.InOrder().Select(row => row[0]));
        Assert.True(table.TryFind("02", out IReadOnlyList<string>? found));
        Assert.Equal("Two", found![0]);
        Assert.True(table.Remove("2"));
        Assert.True(table.TryFind("2", out found));
        Assert.Equal("Again", found![0]);
        Assert.False(table.Remove("99"));
        Assert.Throws<FormatException>(() => table.Remove("not a number"));
        Assert.Equal(2, table.Count);
    }

    // Additional tests for edge cases and error handling.
    [Fact]
    public void CsvReader_PreservesQuotedFieldsAndTextKeyOrdering()
    {
        string path = WriteCsv(" Name ,Key,Note\n\"Chair, large\",2,\"first\nsecond\"\nOther,10,\"say \"\"hi\"\"\"\n");
        CsvTable table = CsvTable.Load(new CsvSettings(path, "Key", CsvKeyType.Text));

        Assert.Equal(new[] { "10", "2" }, table.InOrder().Select(row => row[1]));
        Assert.True(table.TryFind("2", out IReadOnlyList<string>? row));
        Assert.Equal("Chair, large", row![0]);
        Assert.Contains("second", row[2]);
        Assert.True(table.TryFind("10", out row));
        Assert.Equal("say \"hi\"", row![2]);
    }

    // Tests for handling decimal and date keys with specific culture and format settings.
    [Fact]
    public void DecimalAndDateKeys_UseConfiguredCultureAndFormat()
    {
        string path = WriteCsv("Product,Price,Day\nA,\"1,5\",31/12/2024\nB,\"2,5\",01/01/2025\n");
        CsvTable prices = CsvTable.Load(new CsvSettings(path, "Price", CsvKeyType.Decimal, "fr-FR"));
        Assert.True(prices.TryFind("1,50", out IReadOnlyList<string>? row));
        Assert.Equal("A", row![0]);
        Assert.Equal(new[] { "A", "B" }, prices.InOrder().Select(item => item[0]));

        CsvTable dates = CsvTable.Load(new CsvSettings(path, "Day", CsvKeyType.Date, "en-GB", "dd/MM/yyyy"));
        Assert.Equal(new[] { "A", "B" }, dates.InOrder().Select(item => item[0]));
        Assert.True(dates.Remove("31/12/2024"));
        Assert.Throws<FormatException>(() => dates.TryFind("2024-12-31", out _));
    }

    // Tests for invalid CSV content and error reporting.
    [Theory]
    [InlineData("", "Name", CsvKeyType.Text, typeof(InvalidDataException))]
    [InlineData("Name,,Count\nA,B,1\n", "Name", CsvKeyType.Text, typeof(InvalidDataException))]
    [InlineData("Name,Name\nA,B\n", "Name", CsvKeyType.Text, typeof(InvalidDataException))]
    [InlineData("Name,Count\nA,1\n", "Missing", CsvKeyType.Text, typeof(InvalidDataException))]
    [InlineData("Name,Count\nA\n", "Count", CsvKeyType.Integer, typeof(InvalidDataException))]
    [InlineData("Name,Count\nA,nope\n", "Count", CsvKeyType.Integer, typeof(InvalidDataException))]
    [InlineData("Name,Count\n\"unterminated,1\n", "Count", CsvKeyType.Integer, typeof(Microsoft.VisualBasic.FileIO.MalformedLineException))]
    public void InvalidCsv_ReportsAnError(string content, string keyColumn, CsvKeyType type, Type exceptionType)
    {
        string path = WriteCsv(content);
        Assert.Throws(exceptionType, () => CsvTable.Load(new CsvSettings(path, keyColumn, type)));
    }

    // Tests for the program's behavior when a CSV load fails, ensuring previous records remain accessible.
    [Fact]
    public void FailedLoad_LeavesPreviousRecordsAvailableInMenu()
    {
        string path = WriteCsv("Name,Id\nFirst,1\n");
        string dll = typeof(CsvTable).Assembly.Location;
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add(dll);
        start.ArgumentList.Add(path);
        start.ArgumentList.Add("1");
        using Process process = Process.Start(start)!;
        process.StandardInput.WriteLine("1\n\nId\ninteger\n\n1\n\nMissing\n\n\n3\n9");
        process.StandardInput.Close();
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.Equal(0, process.ExitCode);
        Assert.Contains("Key column 'Missing' was not found", error);
        Assert.Contains("Name: First | Id: 1", output);
    }

    // Helper method to write CSV content to a temporary file. Returns the file path.
    private string WriteCsv(string content)
    {
        string path = System.IO.Path.Combine(_directory, Guid.NewGuid() + ".csv");
        File.WriteAllText(path, content);
        return path;
    }

    // Cleans up the temporary directory and all CSV files created during the tests.
    public void Dispose()
    {
        foreach (string file in Directory.GetFiles(_directory))
            File.Delete(file);
        Directory.Delete(_directory);
    }
}
