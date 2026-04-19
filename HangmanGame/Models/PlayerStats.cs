using System.Collections.Generic;

namespace HangmanGame.Models;

public class CategoryStats
{
    public int GamesPlayed { get; set; }
    public int GamesWon { get; set; }
}

public class PlayerStats
{
    public string PlayerName { get; set; } = string.Empty;
    public Dictionary<string, CategoryStats> Categories { get; set; } = new();
}
