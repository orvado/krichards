using System.Globalization;
using Microsoft.VisualBasic.FileIO;

/// <summary>Specifies the type of the key column in the CSV table.</summary>
public enum CsvKeyType { Text, Integer, Decimal, Date }

public sealed record CsvSettings(string Path, string KeyColumn, CsvKeyType KeyType,
    string Culture = "", string DateFormat = "yyyy-MM-dd");

/// <summary>
/// CSV records indexed by one configured column.
/// This generic class allows efficient lookups of all types of CSV records based on a specified key column.
/// The key column is used to index the records for efficient lookups.
/// </summary>
public sealed class CsvTable
{
    /// <summary>Represents a key for indexing CSV records.</summary>
    private readonly record struct Key(string? Text, long Integer, decimal Decimal, DateTime Date);

    /// <summary>Binary search tree for storing CSV records indexed by the key.</summary>
    private readonly BinarySearchTree<Key, string[]> _tree;

    /// <summary>Culture info used for parsing CSV values.</summary>
    private readonly CultureInfo _culture;
    /// <summary>Settings used to configure the CSV table.</summary>
    private readonly CsvSettings _settings;

    /// <summary>Initializes a new instance of the CSV table with the specified settings, culture, and headers.</summary>
    private CsvTable(CsvSettings settings, CultureInfo culture, string[] headers)
    {
        _settings = settings;
        _culture = culture;
        Headers = Array.AsReadOnly(headers);
        _tree = new BinarySearchTree<Key, string[]>(Comparer<Key>.Create((a, b) =>
            settings.KeyType switch
            {
                CsvKeyType.Text => string.CompareOrdinal(a.Text, b.Text),
                CsvKeyType.Integer => a.Integer.CompareTo(b.Integer),
                CsvKeyType.Decimal => a.Decimal.CompareTo(b.Decimal),
                CsvKeyType.Date => a.Date.CompareTo(b.Date),
                _ => throw new InvalidOperationException("Unsupported key type.")
            }));
    }

    public IReadOnlyList<string> Headers { get; }
    public int Count => _tree.Count;
    /// <summary>Returns the CSV records in in-order traversal of the key index.</summary>
    public IEnumerable<IReadOnlyList<string>> InOrder() =>
        _tree.InOrder().Select(fields => Array.AsReadOnly(fields));

    /// <summary>Loads a CSV table from the specified settings.</summary>
    /// <param name="settings">The settings used to configure the CSV table.</param>
    /// <returns>A new instance of the CSV table.</returns>
    public static CsvTable Load(CsvSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        // Validate the provided settings before proceeding.
        if (string.IsNullOrWhiteSpace(settings.Path) || string.IsNullOrWhiteSpace(settings.KeyColumn))
            throw new ArgumentException("CSV path and key column are required.");
        if (!Enum.IsDefined(settings.KeyType))
            throw new ArgumentException("Unsupported key type.");
        CultureInfo culture = CultureInfo.GetCultureInfo(settings.Culture);
        if (settings.KeyType == CsvKeyType.Date)
        {
            if (string.IsNullOrEmpty(settings.DateFormat))
                throw new ArgumentException("A date format is required.");
            // Validate the format even when the file contains no records.
            _ = DateTime.Now.ToString(settings.DateFormat, culture);
        }

        // Open the CSV file for reading using a TextFieldParser.
        using var parser = new TextFieldParser(settings.Path)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        // Configure the parser to use comma as the delimiter and read the header row.
        parser.SetDelimiters(",");
        string[]? headers = parser.ReadFields();
        if (headers is null)
            throw new InvalidDataException("The CSV file has no header.");
        string[] names = headers.Select(name => name.Trim()).ToArray();
        // Ensure the key column exists and is valid.
        if (names.Any(string.IsNullOrEmpty) || names.Distinct(StringComparer.Ordinal).Count() != names.Length)
            throw new InvalidDataException("CSV column names must be nonempty and unique.");
        int keyIndex = Array.IndexOf(names, settings.KeyColumn.Trim());
        if (keyIndex < 0)
            throw new InvalidDataException($"Key column '{settings.KeyColumn}' was not found.");

        // Create a new CSV table instance to hold the parsed records.
        var table = new CsvTable(settings, culture, headers);
        int recordNumber = 1;
        while (!parser.EndOfData)
        {
            // Read and parse each record in the CSV file.
            recordNumber++;
            string[]? fields = parser.ReadFields();
            if (fields is null)
                continue;
            if (fields.Length != headers.Length)
                throw new InvalidDataException($"CSV record {recordNumber} has {fields.Length} fields; expected {headers.Length}.");
            if (!table.TryParseKey(fields[keyIndex], out Key key))
                throw new InvalidDataException($"CSV record {recordNumber} has an invalid key in column '{settings.KeyColumn}'.");
            table._tree.Insert(key, fields);
        }
        return table;
    }

    /// <summary>
    /// Attempts to find a CSV record by its key.
    /// </summary>
    /// <param name="text">The key value as text.</param>
    /// <param name="row">The output row if found.</param>
    /// <returns>True if the record is found; otherwise, false.</returns>
    public bool TryFind(string text, out IReadOnlyList<string>? row)
    {
        Key key = ParseKey(text);
        if (_tree.TryGetValue(key, out string[] fields))
        {
            row = Array.AsReadOnly(fields);
            return true;
        }
        row = null;
        return false;
    }

    /// <summary>
    /// Removes a CSV record by its key.
    /// </summary>
    /// <param name="text">The key value as text.</param>
    /// <returns>True if the record was removed; otherwise, false.</returns>
    public bool Remove(string text) => _tree.Remove(ParseKey(text));

    /// <summary>
    /// Parses the key from the specified text.
    /// </summary>
    /// <param name="text">The key value as text.</param>
    /// <returns>The parsed key.</returns>
    private Key ParseKey(string text)
    {
        if (!TryParseKey(text, out Key key))
            throw new FormatException($"Invalid {_settings.KeyType.ToString().ToLowerInvariant()} key '{text}'.");
        return key;
    }

    /// <summary>
    /// Attempts to parse the key from the specified text.
    /// </summary>
    /// <param name="text">The key value as text.</param>
    /// <param name="key">The output key if parsing is successful.</param>
    /// <returns>True if the key was successfully parsed; otherwise, false.</returns>
    private bool TryParseKey(string text, out Key key)
    {
        key = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        switch (_settings.KeyType)
        {
            case CsvKeyType.Text:
                key = new Key(text, 0, 0, default);
                return true;
            case CsvKeyType.Integer:
                if (long.TryParse(text, NumberStyles.Integer, _culture, out long integer))
                {
                    key = new Key(null, integer, 0, default);
                    return true;
                }
                return false;
            case CsvKeyType.Decimal:
                if (decimal.TryParse(text, NumberStyles.Number, _culture, out decimal number))
                {
                    key = new Key(null, 0, number, default);
                    return true;
                }
                return false;
            case CsvKeyType.Date:
                if (DateTime.TryParseExact(text, _settings.DateFormat, _culture,
                    DateTimeStyles.None, out DateTime date))
                {
                    key = new Key(null, 0, 0, date);
                    return true;
                }
                return false;
            default:
                throw new InvalidOperationException("Unsupported key type.");
        }
    }
}
