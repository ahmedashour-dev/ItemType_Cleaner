using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

class Program
{
    static void Main()
    {
        Console.WriteLine("========================================================");
        Console.WriteLine("    Itemtype Cleaner Pro - Append Mode (Safe Edition)");
        Console.WriteLine("========================================================");

        const string configFile = "CleanerConfig.ini";
        const string deletedFile = "Deleted_Items.txt";  // هيتم الإضافة عليه (Append)

        if (!File.Exists(configFile))
        {
            CreateDefaultConfig(configFile);
            Console.WriteLine($"\n{configFile} created → Edit it and run again.");
            Pause();
            return;
        }

        var config = new ConfigReader(configFile);
        string inputFile = config.InputFile?.Trim() ?? "Itemtype.txt";

        if (!File.Exists(inputFile))
        {
            Error($"Input file not found: {inputFile}\nCheck 'Input File =' in {configFile}");
            return;
        }

        if (!config.HasAnyRule())
        {
            Console.WriteLine("\nNo deletion rules found in config → Nothing to do.");
            Pause();
            return;
        }

        Console.WriteLine($"\nReading from: {inputFile}");
        Console.WriteLine($"Rules loaded from: {configFile}\n");

        int deletedCount = 0;
        var deletedLines = new List<string>();
        var keptLines = new List<string>();

        foreach (string line in File.ReadAllLines(inputFile, System.Text.Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            {
                keptLines.Add(line);
                continue;
            }

            var item = new TempItem();
            try { item.Parse(line); }
            catch { keptLines.Add(line); continue; }

            if (config.ShouldDelete(item))
            {
                deletedLines.Add(line);
                deletedCount++;
            }
            else
            {
                keptLines.Add(line);
            }
        }

        // 1. إضافة المحذوفات في آخر الملف القديم (Append Mode)
        if (deletedLines.Count > 0)
        {
            File.AppendAllLines(deletedFile, deletedLines, System.Text.Encoding.UTF8);
            Console.WriteLine($"→ {deletedCount} items appended to: {deletedFile}");
        }
        else
        {
            Console.WriteLine("→ No new items to delete this time.");
        }

        // 2. حفظ الملف النظيف باسم جديد + تاريخ وساعة (آمن 100%)
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string cleanFile = $"Itemtype_Clean_{timestamp}.txt";
        File.WriteAllLines(cleanFile, keptLines, System.Text.Encoding.UTF8);
        Console.WriteLine($"→ Clean file saved as: {cleanFile}");

        Console.WriteLine("\n========================================================");
        Console.WriteLine("                  Operation completed successfully!");
        Console.WriteLine("========================================================");
        Pause();
    }

    static void CreateDefaultConfig(string path)
    {
        string[] content =
        {
            "[Configuration]",
            "",
            "# Input file name (change it anytime)",
            "Input File = Itemtype.txt",
            "",
            "# Delete by ID range (leave empty to disable)",
            "Min ID = ",
            "Max ID = ",
            "",
            "# Delete by Level range",
            "Min Level = ",
            "Max Level = ",
            "",
            "# Delete if name contains these words",
            "Name Contains = Super",
            "Name Contains = Starter",
            "Name Contains = Pack",
            "Name Contains = Elite",
            "Name Contains = Heaven",
            "",
            "# Delete by Class (1=Armor, 4=Weapon, etc.)",
            "Delete Class = ",
            "",
            "# Delete by Conquer Points",
            "Min CPs = ",
            "Max CPs = ",
            "",
            "# Delete specific single IDs",
            "Single ID = 728084",
            "Single ID = 728085",
            "Single ID = 728086",
            "Single ID = 728087",
            "Single ID = 728088",
            "Single ID = 728089",
            "Single ID = 728090"
        };
        File.WriteAllLines(path, content, System.Text.Encoding.UTF8);
    }

    static void Error(string msg) { Console.WriteLine("\nERROR: " + msg); Pause(); }
    static void Pause() { Console.WriteLine("\nPress any key to exit..."); Console.ReadKey(); }
}

// =============================================
// Config Reader - Handles empty fields correctly
// =============================================
class ConfigReader
{
    public string InputFile;
    public int? MinID, MaxID;
    public int? MinLevel, MaxLevel;
    public int? MinCPs, MaxCPs;
    public int? DeleteClass;
    public List<string> NameContains = new();
    public List<uint> SingleIDs = new();

    public ConfigReader(string path)
    {
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.StartsWith("#") || line.StartsWith("[") || string.IsNullOrEmpty(line)) continue;

            var parts = line.Split(new[] { '=' }, 2);
            if (parts.Length != 2) continue;

            string key = parts[0].Trim();
            string val = parts[1].Trim().Trim('"');

            switch (key)
            {
                case "Input File": InputFile = string.IsNullOrWhiteSpace(val) ? null : val; break;
                case "Min ID": MinID = ParseInt(val); break;
                case "Max ID": MaxID = ParseInt(val); break;
                case "Min Level": MinLevel = ParseInt(val); break;
                case "Max Level": MaxLevel = ParseInt(val); break;
                case "Min CPs": MinCPs = ParseInt(val); break;
                case "Max CPs": MaxCPs = ParseInt(val); break;
                case "Delete Class": DeleteClass = ParseInt(val); break;
                case "Name Contains":
                    if (!string.IsNullOrWhiteSpace(val))
                        NameContains.Add(val);
                    break;
                case "Single ID":
                    if (uint.TryParse(val, out uint id))
                        SingleIDs.Add(id);
                    break;
            }
        }
    }

    int? ParseInt(string s) => int.TryParse(s, out int v) && !string.IsNullOrWhiteSpace(s) ? v : (int?)null;

    public bool ShouldDelete(TempItem item)
    {
        if (SingleIDs.Contains(item.ID)) return true;

        if (MinID.HasValue && MaxID.HasValue && item.ID >= MinID && item.ID <= MaxID) return true;
        if (MinID.HasValue && !MaxID.HasValue && item.ID >= MinID) return true;
        if (MaxID.HasValue && !MinID.HasValue && item.ID <= MaxID) return true;

        if (MinLevel.HasValue && MaxLevel.HasValue && item.Level >= MinLevel && item.Level <= MaxLevel) return true;
        if (MinLevel.HasValue && !MaxLevel.HasValue && item.Level >= MinLevel) return true;
        if (MaxLevel.HasValue && !MinLevel.HasValue && item.Level <= MaxLevel) return true;

        if (NameContains.Count > 0 && NameContains.Any(w => item.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
            return true;

        if (DeleteClass.HasValue && item.Class == DeleteClass.Value) return true;

        if (MinCPs.HasValue && MaxCPs.HasValue && item.ConquerPointsWorth >= MinCPs && item.ConquerPointsWorth <= MaxCPs) return true;
        if (MinCPs.HasValue && !MaxCPs.HasValue && item.ConquerPointsWorth >= MinCPs) return true;
        if (MaxCPs.HasValue && !MinCPs.HasValue && item.ConquerPointsWorth <= MaxCPs) return true;

        return false;
    }

    public bool HasAnyRule() =>
        !string.IsNullOrWhiteSpace(InputFile) ||
        MinID.HasValue || MaxID.HasValue ||
        MinLevel.HasValue || MaxLevel.HasValue ||
        NameContains.Count > 0 ||
        DeleteClass.HasValue ||
        MinCPs.HasValue || MaxCPs.HasValue ||
        SingleIDs.Count > 0;
}

// =============================================
// Temp Item Parser - Matches your original code
// =============================================
class TempItem
{
    public uint ID;
    public string Name = "";
    public byte Class;
    public byte Level;
    public uint ConquerPointsWorth;

    public void Parse(string line)
    {
        string[] d = line.Split(new string[] { "@@" }, StringSplitOptions.None);
        if (d.Length < 53) return;

        uint.TryParse(d[0], out ID);
        if (d.Length > 1) Name = d[1].Trim();
        byte.TryParse(d[2], out Class);
        byte.TryParse(d[4], out Level);
        if (d.Length > 37) uint.TryParse(d[37], out ConquerPointsWorth);
    }
}