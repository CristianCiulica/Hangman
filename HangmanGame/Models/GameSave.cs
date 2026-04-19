using System.Collections.Generic;

namespace HangmanGame.Models;

public class GameSave
{
    public string PlayerName { get; set; } = string.Empty;
    public string Category { get; set; } = "All";
    public string Word { get; set; } = string.Empty;
    public List<char> GuessedLetters { get; set; } = new();
    public int Mistakes { get; set; }
    public int Level { get; set; }
    public int TimeRemaining { get; set; } = 30;
    public string SaveName { get; set; } = string.Empty;
}
