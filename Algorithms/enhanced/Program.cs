using System.Diagnostics;
using Microsoft.VisualBasic.FileIO;

internal static class Program
{
    /// <summary>
    /// Entry point for the CSV management program.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code.</returns>
    private static int Main(string[] args)
    {
        // Initialize CSV settings with the file path and key column.
        var settings = new CsvSettings(
            args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "eBid_Monthly_Sales.csv"),
            "Auction ID", CsvKeyType.Text);
        string? commandLineKey = args.Length > 1 ? args[1] : null;
        CsvTable? table = null;

        // Main program loop for interacting with the CSV table.
        while (true)
        {
            Console.WriteLine("Menu:");
            Console.WriteLine("  1. Load Records");
            Console.WriteLine("  2. Display All Records");
            Console.WriteLine("  3. Find Record");
            Console.WriteLine("  4. Remove Record");
            Console.WriteLine("  9. Exit");
            Console.Write("Enter choice: ");
            string? input = Console.ReadLine();
            if (input is null)
                break;

            switch (input.Trim())
            {
                case "1": // Load Records
                    CsvSettings? selected = ReadSettings(settings);
                    if (selected is null)
                        break;
                    try
                    {
                        var timer = Stopwatch.StartNew();
                        CsvTable loaded = CsvTable.Load(selected);
                        timer.Stop();
                        table = loaded;
                        settings = selected;
                        Console.WriteLine($"{table.Count} records read");
                        Console.WriteLine($"time: {timer.Elapsed.TotalSeconds:F6} seconds");
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
                        or ArgumentException or FormatException or MalformedLineException)
                    {
                        Console.Error.WriteLine($"Could not load CSV: {ex.Message}");
                    }
                    break;
                case "2": // Display All Records
                    if (table is null)
                        Console.WriteLine("Load a CSV file first.");
                    else
                        foreach (IReadOnlyList<string> row in table.InOrder())
                            DisplayRow(table.Headers, row);
                    break;
                case "3": // Find Record
                case "4": // Remove Record
                    if (table is null)
                    {
                        Console.WriteLine("Load a CSV file first.");
                        break;
                    }
                    string defaultKey = settings.KeyType == CsvKeyType.Text &&
                        settings.KeyColumn.Trim() == "Auction ID" ? "98223" : "";
                    string? key = commandLineKey ?? Prompt("Key", defaultKey);
                    if (key is null)
                        break;
                    try
                    {
                        if (input.Trim() == "3")
                        {
                            var timer = Stopwatch.StartNew();
                            bool found = table.TryFind(key, out IReadOnlyList<string>? row);
                            timer.Stop();
                            if (found)
                                DisplayRow(table.Headers, row!);
                            else
                                Console.WriteLine($"Key '{key}' not found.");
                            Console.WriteLine($"time: {timer.Elapsed.TotalSeconds:F6} seconds");
                        }
                        else
                            Console.WriteLine(table.Remove(key) ? "Record removed." : $"Key '{key}' not found.");
                    }
                    catch (FormatException ex)
                    {
                        Console.Error.WriteLine(ex.Message);
                    }
                    break;
                case "9": // Exit the Program
                    Console.WriteLine("Good bye.");
                    return 0;
                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }
        Console.WriteLine("Good bye.");
        return 0;
    }

/// <summary>
/// Reads and updates CSV settings based on user input. Returns the updated settings or null if the operation is canceled.
/// </summary>
/// <param name="current">The current CSV settings.</param>
/// <returns>The updated CSV settings or null if canceled.</returns>
    private static CsvSettings? ReadSettings(CsvSettings current)
    {
        string? path = Prompt("CSV path", current.Path);
        if (path is null) return null;

        string? column = Prompt("Key column", current.KeyColumn);
        if (column is null) return null;
        
        string? type = Prompt("Key type (text, integer, decimal, date)", current.KeyType.ToString());
        if (type is null) return null;
        
        if (!Enum.GetNames<CsvKeyType>().Contains(type, StringComparer.OrdinalIgnoreCase) ||
            !Enum.TryParse(type, true, out CsvKeyType keyType))
        {
            Console.Error.WriteLine("Invalid key type. Choose text, integer, decimal, or date.");
            return null;
        }
        string culture = current.Culture;
        string dateFormat = current.DateFormat;
        
        if (keyType != CsvKeyType.Text)
        {
            string? selectedCulture = Prompt("Culture (invariant or a name such as en-US)",
                string.IsNullOrEmpty(culture) ? "invariant" : culture);
            if (selectedCulture is null) return null;
            culture = selectedCulture.Equals("invariant", StringComparison.OrdinalIgnoreCase) ? "" : selectedCulture;
        }
        if (keyType == CsvKeyType.Date)
        {
            string? selectedFormat = Prompt("Date format", dateFormat);
            if (selectedFormat is null) return null;
            dateFormat = selectedFormat;
        }
        return new CsvSettings(path, column, keyType, culture, dateFormat);
    }

    /// <summary>
    /// Prompts the user for input with a label and a default value. Returns the user's input or null if canceled.
    /// </summary>
    /// <param name="label">The label to display to the user.</param>
    /// <param name="defaultValue">The default value to use if the user provides no input.</param>
    /// <returns>The user's input, the default value if no input is provided, or null if canceled.</returns>
    private static string? Prompt(string label, string defaultValue)
    {
        Console.Write($"{label} [{defaultValue}]: ");
        string? value = Console.ReadLine();
        return value is null ? null : value.Length == 0 ? defaultValue : value;
    }

    /// <summary>
    /// Displays a single row of CSV data with headers.
    /// </summary>
    /// <param name="headers">The list of CSV headers.</param>
    /// <param name="row">The CSV row data corresponding to the headers.</param>
    private static void DisplayRow(IReadOnlyList<string> headers, IReadOnlyList<string> row)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            if (i > 0) Console.Write(" | ");
            Console.Write($"{headers[i]}: {row[i]}");
        }
        Console.WriteLine();
    }
}
