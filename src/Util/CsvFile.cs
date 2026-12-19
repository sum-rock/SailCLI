// Writes a new spreadsheet-readable CSV with invariant numbers and quoted text.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SailCLI.Util
{
    internal static class CsvFile
    {
        public static IEnumerable<object[]> CatalogRows(
            string kind,
            IEnumerable<(int Id, string Name, string Internal)> entries
        )
        {
            bool includePrefab = kind == "goods" || kind == "sails";
            yield return includePrefab
                ? new object[] { "id", "name", "prefab" }
                : new object[] { "id", "name" };
            foreach (var entry in entries.OrderBy(row => row.Id))
                yield return includePrefab
                    ? new object[] { entry.Id, entry.Name, entry.Internal }
                    : new object[] { entry.Id, entry.Name };
        }

        public static string Write(string directory, string kind, IEnumerable<object[]> rows)
        {
            var data = new StringBuilder();
            foreach (var row in rows)
                data.AppendLine(string.Join(",", row.Select(Cell)));
            Directory.CreateDirectory(directory);
            string stamp = DateTime.Now.ToString(
                "yyyyMMdd-HHmmss-fffffff",
                CultureInfo.InvariantCulture
            );
            string path = Path.Combine(directory, $"{kind}-{stamp}.csv");
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(true)))
                writer.Write(data.ToString());
            return path;
        }

        private static string Cell(object value)
        {
            var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            return value is string ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }
    }
}
