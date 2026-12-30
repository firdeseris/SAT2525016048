using System.Data;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace Localization;

public sealed class LanguageFiles
{
    private readonly string directory;
    private readonly ILogger<LanguageFiles> logger;
    private readonly object gate = new();
    private readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };
    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? cached;
    private DateTime nextCheck;
    private (string Name, long Length, DateTime LastWrite)[] stamps = [];

    public LanguageFiles(FileStorage.ExternalFileStorageService storage, ILogger<LanguageFiles> logger)
    {
        directory = storage.LanguagesRootPath;
        this.logger = logger;
        Directory.CreateDirectory(directory);
    }

    public static CultureInfo Culture(string code)
    {
        if (!Regex.IsMatch(code, @"^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*$"))
            throw new InvalidOperationException("Enter a valid language code, such as tr, en or en-US.");
        return CultureInfo.GetCultureInfo(code);
    }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Read()
    {
        lock (gate)
        {
            if (cached is not null && DateTime.UtcNow < nextCheck) return cached;
            nextCheck = DateTime.UtcNow.AddSeconds(1);
            try
            {
                var latest = new DirectoryInfo(directory).GetFiles("*.json").OrderBy(x => x.Name, StringComparer.Ordinal)
                    .Select(x => (x.Name, x.Length, x.LastWriteTimeUtc)).ToArray();
                if (cached is null || !stamps.SequenceEqual(latest))
                {
                    stamps = latest;
                    cached = ReadFiles();
                }
            }
            catch (Exception ex) when (cached is not null && ex is IOException or JsonException or InvalidOperationException or CultureNotFoundException)
            {
                logger.LogError(ex, "Language files could not be read; the last valid translations are being used.");
            }
            return cached!;
        }
    }

    private Dictionary<string, IReadOnlyDictionary<string, string>> ReadFiles()
    {
        var result = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.GetFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            var code = Path.GetFileNameWithoutExtension(path);
            var culture = Culture(code);
            // Tek ve güvenli bir dosya adı kullanılır (ör. en-US.json).
            if (code != culture.Name)
                throw new InvalidOperationException($"The language file must be named {culture.Name}.json.");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException($"{code}.json must contain key-text pairs.");
            var words = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in document.RootElement.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(item.Name) || item.Value.ValueKind != JsonValueKind.String ||
                    !words.TryAdd(item.Name, item.Value.GetString()!))
                    throw new InvalidOperationException($"{code}.json contains an empty or duplicate key, or a non-text value.");
            }
            result.Add(code, words);
        }
        return result;
    }

    public CultureInfo[] Cultures => Read().Keys.Select(Culture).OrderBy(x => x.NativeName).ToArray();

    public DataTable CreateTable()
    {
        var languages = Read();
        var table = new DataTable { Locale = CultureInfo.InvariantCulture, CaseSensitive = true };
        table.Columns.Add("Key", typeof(string));
        table.PrimaryKey = [table.Columns["Key"]!];
        foreach (var code in languages.Keys.Order(StringComparer.Ordinal))
            table.Columns.Add(code, typeof(string)).DefaultValue = "";
        foreach (var key in languages.Values.SelectMany(x => x.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            var row = table.NewRow();
            row["Key"] = key;
            foreach (var (code, words) in languages) row[code] = words.GetValueOrDefault(key, "");
            table.Rows.Add(row);
        }
        table.AcceptChanges();
        return table;
    }

    // Yetki kontrolü LanguageAdministrationService içinde yapılır.
    internal void Save(DataTable table)
    {
        lock (gate)
        {
            var current = ReadFiles();
            var result = current.ToDictionary(x => x.Key, x => new Dictionary<string, string>(x.Value), StringComparer.OrdinalIgnoreCase);
            var columns = table.Columns.Cast<DataColumn>().Skip(1).ToArray();
            if (current.Keys.Any(code => !columns.Any(column => column.ColumnName == code)))
                throw new InvalidOperationException("The language files have changed. Reload the page and reapply your changes.");
            foreach (var column in columns)
            {
                var code = Culture(column.ColumnName).Name;
                var added = column.ExtendedProperties.ContainsKey("New");
                if (added && result.ContainsKey(code) || !added && !result.ContainsKey(code))
                    throw new InvalidOperationException("The language files have changed. Reload the page and reapply your changes.");
                if (added) result.Add(code, new(StringComparer.Ordinal));
            }
            foreach (DataRow row in table.Rows)
            {
                var deleted = row.RowState == DataRowState.Deleted;
                var added = row.RowState == DataRowState.Added;
                var key = (string)row["Key", deleted ? DataRowVersion.Original : DataRowVersion.Current];
                if (string.IsNullOrWhiteSpace(key) || key.Length > 200)
                    throw new InvalidOperationException("Keys must contain 1-200 characters.");
                var originalKey = added ? key : (string)row["Key", DataRowVersion.Original];
                foreach (var column in columns)
                {
                    var words = result[column.ColumnName];
                    var newLanguage = column.ExtendedProperties.ContainsKey("New");
                    var before = added || newLanguage ? "" : row[column, DataRowVersion.Original].ToString()!;
                    var after = deleted ? "" : row[column].ToString()!;
                    if (!newLanguage && !deleted && !added && key == originalKey && before == after) continue;
                    if (!newLanguage && (added || key != originalKey) && words.ContainsKey(key))
                        throw new InvalidOperationException($"The key {key} already exists in the files.");
                    if (!newLanguage && words.GetValueOrDefault(originalKey, "") != before)
                        throw new InvalidOperationException($"{originalKey} ({column.ColumnName}) was changed by another operation. Reload the page.");
                    if (deleted || key != originalKey) words.Remove(originalKey);
                    if (!deleted) words[key] = after;
                }
            }
            // Önce tüm içerikler hazırlanır; her dosya geçici dosya üzerinden değiştirilir.
            var pending = new List<(string Temporary, string Target)>();
            try
            {
                foreach (var (code, words) in result)
                {
                    if (current.TryGetValue(code, out var old) && old.Count == words.Count &&
                        words.All(x => old.TryGetValue(x.Key, out var text) && text == x.Value)) continue;
                    var target = Path.Combine(directory, code + ".json");
                    var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    pending.Add((temporary, target));
                    File.WriteAllText(temporary, JsonSerializer.Serialize(words.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value), jsonOptions));
                }
                foreach (var (temporary, target) in pending) File.Move(temporary, target, overwrite: true);
                cached = null;
                nextCheck = DateTime.MinValue;
            }
            finally
            {
                foreach (var (temporary, _) in pending)
                    if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
