using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace DSPCalculator.Logic
{
    /// <summary>
    /// Ein gespeicherter Rechner-Stand (eine .txt-Datei im Ordner DSPCalculator).
    /// </summary>
    public class SavedCalcEntry
    {
        public string Name;
        public string FilePath;
        public DateTime LastWriteTime;
        public string Summary;
    }

    /// <summary>
    /// Datei-Logik fuer gespeicherte Rechnungen. Bewusst ohne Unity-/Spiel-Abhaengigkeit, damit sie getestet werden kann.
    /// Jede Rechnung ist eine Datei "&lt;Name&gt;.txt" mit genau dem Code des Kopieren-Buttons (DSPCalcData,...).
    /// </summary>
    public class SavedCalcStore
    {
        public const string FolderName = "DSPCalculator";
        public const int MaxNameLength = 60;
        private const string DataHeader = "DSPCalcData,";

        private static readonly char[] invalidNameChars = Path.GetInvalidFileNameChars();
        private static readonly string[] reservedNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

        public SavedCalcStore(string documentFolder)
        {
            Folder = Path.Combine(documentFolder ?? "", FolderName);
        }

        public string Folder { get; private set; }

        /// <summary>Entfernt fuer Dateinamen verbotene Zeichen, kuerzt auf MaxNameLength. Kann "" liefern.</summary>
        public static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";
            StringBuilder sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                if (Array.IndexOf(invalidNameChars, c) < 0 && !char.IsControl(c))
                    sb.Append(c);
            }
            string name = TrimName(sb.ToString());
            if (name.Length > MaxNameLength)
                name = TrimName(name.Substring(0, MaxNameLength));
            if (name.Length > 0 && IsReservedName(name))
                name += "_";
            return name;
        }

        private static string TrimName(string name)
        {
            return name.TrimStart(' ').TrimEnd(' ', '.');
        }

        private static bool IsReservedName(string name)
        {
            int dot = name.IndexOf('.');
            string stem = dot >= 0 ? name.Substring(0, dot) : name;
            return reservedNames.Contains(stem.TrimEnd(' ').ToUpperInvariant());
        }

        /// <summary>Namensvorschlag: "Erstes Zielprodukt Rate" plus " +N" bei weiteren Zielen; ohne Ziel der Fallback.</summary>
        public static string SuggestName(string firstItemName, double firstSpeed, int targetCount, string fallback)
        {
            if (targetCount <= 0 || string.IsNullOrWhiteSpace(firstItemName))
                return fallback;
            string name = firstItemName.Trim() + " " + firstSpeed.ToString("0.##", CultureInfo.InvariantCulture);
            if (targetCount > 1)
                name += " +" + (targetCount - 1).ToString(CultureInfo.InvariantCulture);
            return name;
        }

        /// <summary>Liest die Zielprodukte aus dem Kopf eines DSPCalcData-Codes, z. B. "Weiße Matrix 600, Quantenchip 120".</summary>
        public static string SummaryFromData(string data)
        {
            if (data == null || !data.StartsWith(DataHeader, StringComparison.Ordinal))
                return "";
            int quote = data.IndexOf('"');
            if (quote < 0)
                return "";
            string header = data.Substring(DataHeader.Length, quote - DataHeader.Length);
            List<string> targets = new List<string>();
            foreach (string part in header.Split(','))
            {
                if (part.Length == 0)
                    continue;
                int colon = part.LastIndexOf(':');
                if (colon < 0)
                {
                    // Dezimalkomma der Rate (z. B. "12,5") wurde als Trenner gelesen -> an den vorigen Eintrag haengen
                    if (targets.Count > 0)
                        targets[targets.Count - 1] += "," + part;
                    continue;
                }
                targets.Add(part.Substring(0, colon) + " " + part.Substring(colon + 1));
            }
            return string.Join(", ", targets.ToArray());
        }

        public static int PageCount(int total, int perPage)
        {
            if (perPage <= 0 || total <= 0)
                return 1;
            return (total + perPage - 1) / perPage;
        }

        public static int ClampPage(int page, int total, int perPage)
        {
            int max = PageCount(total, perPage) - 1;
            if (page < 0)
                return 0;
            return page > max ? max : page;
        }

        /// <summary>
        /// Dateipfad zu einem Namen. Ein Name, der bereits als Datei existiert (z. B. von Hand hineinkopiert,
        /// auch laenger als MaxNameLength), wird unveraendert verwendet; sonst der bereinigte Name.
        /// </summary>
        public string PathFor(string name)
        {
            if (!string.IsNullOrEmpty(name) && name.IndexOfAny(invalidNameChars) < 0)
            {
                string exact = Path.Combine(Folder, name + ".txt");
                if (File.Exists(exact))
                    return exact;
            }
            return Path.Combine(Folder, SanitizeName(name) + ".txt");
        }

        public bool Exists(string name)
        {
            if (SanitizeName(name).Length == 0)
                return false;
            return File.Exists(PathFor(name));
        }

        /// <summary>Speichert (ueberschreibt) die Rechnung. ArgumentException, wenn vom Namen nichts uebrig bleibt.</summary>
        public void Save(string name, string data)
        {
            if (SanitizeName(name).Length == 0)
                throw new ArgumentException("Name is empty after removing invalid characters.", "name");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathFor(name), data ?? "", new UTF8Encoding(false));
        }

        public string Load(string name)
        {
            return LoadPath(PathFor(name));
        }

        public void Delete(string name)
        {
            DeletePath(PathFor(name));
        }

        /// <summary>Liest genau diese Datei (z. B. SavedCalcEntry.FilePath). Fehlt sie, gibt es eine IOException – kein Ausweichen auf aehnliche Namen.</summary>
        public string LoadPath(string filePath)
        {
            return File.ReadAllText(filePath, Encoding.UTF8).Trim();
        }

        /// <summary>Loescht genau diese Datei, falls vorhanden.</summary>
        public void DeletePath(string filePath)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }

        /// <summary>
        /// Name fuer "Speichern": der Text im Feld, ausser er ist leer oder zeigt noch den alten Vorschlag –
        /// dann der aktuelle Vorschlag (die Ziele koennen sich seitdem geaendert haben), zuletzt der Fallback.
        /// </summary>
        public static string ResolveSaveName(string inputText, string lastSuggestion, string freshSuggestion, string fallback)
        {
            string input = SanitizeName(inputText);
            if (input.Length > 0 && inputText != lastSuggestion)
                return input;
            string fresh = SanitizeName(freshSuggestion);
            if (fresh.Length > 0)
                return fresh;
            return SanitizeName(fallback);
        }

        /// <summary>Alle .txt-Dateien, neueste zuerst. Fehlender Ordner -> leere Liste.</summary>
        public List<SavedCalcEntry> List()
        {
            List<SavedCalcEntry> entries = new List<SavedCalcEntry>();
            if (!Directory.Exists(Folder))
                return entries;
            foreach (FileInfo file in new DirectoryInfo(Folder).GetFiles("*.txt"))
            {
                // "*.txt" passt unter Windows auch auf ".txtx" usw.
                if (!string.Equals(file.Extension, ".txt", StringComparison.OrdinalIgnoreCase))
                    continue;
                string summary;
                try
                {
                    summary = SummaryFromData(File.ReadAllText(file.FullName, Encoding.UTF8).Trim());
                }
                catch (Exception)
                {
                    summary = "";
                }
                entries.Add(new SavedCalcEntry
                {
                    Name = Path.GetFileNameWithoutExtension(file.Name),
                    FilePath = file.FullName,
                    LastWriteTime = file.LastWriteTime,
                    Summary = summary,
                });
            }
            return entries
                .OrderByDescending(e => e.LastWriteTime)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
