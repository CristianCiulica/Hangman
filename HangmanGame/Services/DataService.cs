using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HangmanGame.Models;

namespace HangmanGame.Services;

public static class DataService
{
    private static readonly string[] AllowedCategories =
    {
        "OOP",
        "Programming languages",
        "Cars",
        "Countries"
    };

    private static readonly string DataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
    private static readonly string UsersFile = Path.Combine(DataDir, "users.json");
    private static readonly string StatsFile = Path.Combine(DataDir, "stats.json");
    private static readonly string SavesDir = Path.Combine(DataDir, "saves");
    private static readonly string AvatarsDir = Path.Combine(DataDir, "avatars");
    private static readonly string WordsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Words");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
 
    static DataService()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(SavesDir);
        Directory.CreateDirectory(AvatarsDir);
    }
    
    public static List<User> LoadUsers()
    {
        if (!File.Exists(UsersFile)) 
            return new List<User>();
        var json = File.ReadAllText(UsersFile);
        return JsonSerializer.Deserialize<List<User>>(json, JsonOptions) ?? new List<User>();
    }
    public static void SaveUsers(List<User> users)
    {
        File.WriteAllText(UsersFile, JsonSerializer.Serialize(users, JsonOptions));
    }
    public static void AddUser(User user)
    {
        var users = LoadUsers();
        users.Add(user);
        SaveUsers(users);
    }

    public static string ImportAvatar(string sourcePath, string userName)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            return string.Empty;
        }
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (extension != ".jpg" && extension != ".jpeg" && extension != ".gif" && extension != ".png")
        {
            return string.Empty;
        }

        var safeUser = SanitizeFilePart(userName);
        var destinationFileName = $"{safeUser}_{DateTime.Now:yyyyMMddHHmmss}{extension}";
        var destinationPath = Path.Combine(AvatarsDir, destinationFileName);
        File.Copy(sourcePath, destinationPath, overwrite: true);

        return Path.GetRelativePath(AppDomain.CurrentDomain.BaseDirectory, destinationPath);
    }

    public static string ResolveToAbsolutePath(string relativeOrAbsolutePath)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolutePath))
        {
            return string.Empty;
        }

        if (Path.IsPathRooted(relativeOrAbsolutePath))
        {
            return relativeOrAbsolutePath;
        }

        return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativeOrAbsolutePath));
    }

    public static string ResolveExistingAvatarPath(string relativeOrAbsolutePath)
    {
        var resolved = ResolveToAbsolutePath(relativeOrAbsolutePath);
        if (!string.IsNullOrWhiteSpace(resolved) && File.Exists(resolved))
        {
            return resolved;
        }

        var predefinedDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "Avatars");
        if (!Directory.Exists(predefinedDir))
        {
            return string.Empty;
        }

        var fallback = Directory.GetFiles(predefinedDir, "*.*")
            .FirstOrDefault(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

        return fallback ?? string.Empty;
    }

    public static void DeleteUser(string name)
    {
        var users = LoadUsers();
        var removedUsers = users.Where(u => u.Name == name).ToList();
        users.RemoveAll(u => u.Name == name);
        SaveUsers(users);

        var pattern = $"{SanitizeFilePart(name)}_*.json";
        foreach (var f in Directory.GetFiles(SavesDir, pattern))
            File.Delete(f);

        var allStats = LoadAllStats();
        allStats.RemoveAll(s => s.PlayerName == name);
        SaveAllStats(allStats);

        foreach (var removedUser in removedUsers)
        {
            var avatarAbsolutePath = ResolveToAbsolutePath(removedUser.ImagePath);
            if (!string.IsNullOrWhiteSpace(avatarAbsolutePath) && File.Exists(avatarAbsolutePath))
            {
                File.Delete(avatarAbsolutePath);
            }
        }
    }

    public static Dictionary<string, List<string>> LoadWords()
    {
        var dict = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(WordsDir))
        {
            Directory.CreateDirectory(WordsDir);
            CreateDefaultWords();
        }

        EnsureRequiredWordFiles();

        foreach (var file in Directory.GetFiles(WordsDir, "*.txt"))
        {
            var category = Path.GetFileNameWithoutExtension(file);
            if (!AllowedCategories.Contains(category, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var words = File.ReadAllLines(file)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l.Trim().ToUpper())
                .ToList();
            dict[category] = words;
        }

        if (dict.Count == 0)
        {
            CreateDefaultWords();
            return LoadWords();
        }

        return dict;
    }

    private static void CreateDefaultWords()
    {
        Directory.CreateDirectory(WordsDir);

        File.WriteAllText(Path.Combine(WordsDir, "OOP.txt"),
            "CLASS\nOBJECT\nMETHOD\nFIELD\nENCAPSULATION\nINHERITANCE\nPOLYMORPHISM\nABSTRACTION");

        File.WriteAllText(Path.Combine(WordsDir, "Programming languages.txt"),
            "PYTHON\nJAVA\nCSHARP\nJAVASCRIPT\nRUST\nGO\nSWIFT\nKOTLIN");

        File.WriteAllText(Path.Combine(WordsDir, "Cars.txt"),
            "BMW\nAUDI\nMERCEDES\nTOYOTA\nHONDA\nTESLA\nFORD\nFERRARI");

        File.WriteAllText(Path.Combine(WordsDir, "Countries.txt"),
            "ROMANIA\nITALY\nSPAIN\nFRANCE\nGERMANY\nCANADA\nJAPAN\nBRAZIL");
    }

    private static void EnsureRequiredWordFiles()
    {
        foreach (var category in AllowedCategories)
        {
            var path = Path.Combine(WordsDir, $"{category}.txt");
            if (!File.Exists(path))
            {
                CreateDefaultWords();
                break;
            }
        }
    }

    public static void SaveGame(GameSave save)
    {
        var fileName = $"{SanitizeFilePart(save.PlayerName)}_{SanitizeFilePart(save.SaveName)}.json";
        var path = Path.Combine(SavesDir, fileName);
        File.WriteAllText(path, JsonSerializer.Serialize(save, JsonOptions));
    }

    public static List<GameSave> LoadSaves(string playerName)
    {
        var saves = new List<GameSave>();
        var pattern = $"{SanitizeFilePart(playerName)}_*.json";
        if (!Directory.Exists(SavesDir)) return saves;

        foreach (var file in Directory.GetFiles(SavesDir, pattern))
        {
            var json = File.ReadAllText(file);
            var save = JsonSerializer.Deserialize<GameSave>(json, JsonOptions);
            if (save != null) saves.Add(save);
        }
        return saves;
    }

    public static List<PlayerStats> LoadAllStats()
    {
        if (!File.Exists(StatsFile)) 
            return new List<PlayerStats>();
        var json = File.ReadAllText(StatsFile);
        return JsonSerializer.Deserialize<List<PlayerStats>>(json, JsonOptions) ?? new List<PlayerStats>();
    }

    public static void SaveAllStats(List<PlayerStats> stats)
    {
        File.WriteAllText(StatsFile, JsonSerializer.Serialize(stats, JsonOptions));
    }

    public static void RecordGame(string playerName, string category, bool won)
    {
        var allStats = LoadAllStats();
        var ps = allStats.FirstOrDefault(s => s.PlayerName == playerName);
        if (ps == null)
        {
            ps = new PlayerStats { PlayerName = playerName };
            allStats.Add(ps);
        }

        if (!ps.Categories.ContainsKey(category))
            ps.Categories[category] = new CategoryStats();

        ps.Categories[category].GamesPlayed++;
        if (won) 
            ps.Categories[category].GamesWon++;

        SaveAllStats(allStats);
    }

    private static string SanitizeFilePart(string input)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return new string(input.Where(c => !invalidChars.Contains(c)).ToArray()).Trim();
    }
}
