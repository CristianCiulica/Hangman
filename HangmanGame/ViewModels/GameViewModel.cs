using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HangmanGame.Models;
using HangmanGame.Services;

namespace HangmanGame.ViewModels;

public partial class GameViewModel : ViewModelBase
{
    private const int MaxMistakes = 6;
    private const int WinLevels = 3;
    private const int TimerSeconds = 30;

    private readonly User _currentUser;
    private readonly Dictionary<string, List<string>> _allWords;
    private readonly Random _random = new();
    private DispatcherTimer? _timer;

    private string _currentWord = string.Empty;
    private readonly List<char> _guessedLetters = new();

    [ObservableProperty] private string _playerName = string.Empty;
    [ObservableProperty] private string _playerImagePath = string.Empty;
    [ObservableProperty] private Bitmap? _playerAvatarImage;
    [ObservableProperty] private string _displayWord = string.Empty;
    [ObservableProperty] private int _mistakes;
    [ObservableProperty] private int _level;
    [ObservableProperty] private int _timeRemaining = TimerSeconds;
    [ObservableProperty] private string _selectedCategory = "All";
    [ObservableProperty] private string _gameStatus = string.Empty;
    [ObservableProperty] private bool _isGameActive;
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private string _gameOverMessage = string.Empty;
    [ObservableProperty] private string _livesText = string.Empty;

    [ObservableProperty] private bool _isSaveDialogOpen;
    [ObservableProperty] private string _saveNameInput = string.Empty;
    [ObservableProperty] private bool _isOpenDialogOpen;
    [ObservableProperty] private GameSave? _selectedSavedGame;

    [ObservableProperty] private bool _isAboutOpen;
    [ObservableProperty] private string _studentName = "Ciulică Cristian";
    [ObservableProperty] private string _groupName = "grupa 10LF341";
    [ObservableProperty] private string _specialization = "informatica aplicata";

    public ObservableCollection<LetterViewModel> Letters { get; } = new();
    public ObservableCollection<string> Categories { get; } = new();
    public ObservableCollection<HangmanPartViewModel> HangmanParts { get; } = new();
    public ObservableCollection<GameSave> SavedGames { get; } = new();

    public event Action? BackToLogin;
    public event Action? ShowStatisticsRequested;

    public ICommand NewGameCommand { get; }
    public ICommand SaveGameCommand { get; }
    public ICommand OpenGameCommand { get; }
    public ICommand StatisticsCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand GuessLetterCommand { get; }
    public ICommand SetCategoryCommand { get; }
    public ICommand ConfirmSaveCommand { get; }
    public ICommand CancelSaveDialogCommand { get; }
    public ICommand LoadSelectedSaveCommand { get; }
    public ICommand CloseOpenDialogCommand { get; }
    public ICommand AboutCommand { get; }
    public ICommand CloseAboutCommand { get; }
    public ICommand BackCommand { get; }

    public GameViewModel(User user)
    {
        _currentUser = user;
        PlayerName = user.Name;
        PlayerImagePath = user.ResolvedImagePath;
        PlayerAvatarImage = user.AvatarImage;
        _allWords = DataService.LoadWords();

        NewGameCommand = new RelayCommand(StartNewGame);
        SaveGameCommand = new RelayCommand(SaveCurrentGame, () => IsGameActive);
        OpenGameCommand = new RelayCommand(OpenSavedGame);
        StatisticsCommand = new RelayCommand(() => ShowStatisticsRequested?.Invoke());
        CancelCommand = new RelayCommand(Cancel);
        GuessLetterCommand = new RelayCommand<string>(GuessLetter);
        SetCategoryCommand = new RelayCommand<string>(SetCategory);
        ConfirmSaveCommand = new RelayCommand(ConfirmSave, () => IsSaveDialogOpen && IsGameActive && !string.IsNullOrWhiteSpace(SaveNameInput));
        CancelSaveDialogCommand = new RelayCommand(CancelSaveDialog);
        LoadSelectedSaveCommand = new RelayCommand(LoadSelectedSave, () => SelectedSavedGame != null);
        CloseOpenDialogCommand = new RelayCommand(CloseOpenDialog);
        AboutCommand = new RelayCommand(() => IsAboutOpen = true);
        CloseAboutCommand = new RelayCommand(() => IsAboutOpen = false);
        BackCommand = new RelayCommand(Cancel);

        Categories.Add("All");
        foreach (var cat in _allWords.Keys.OrderBy(k => k))
            Categories.Add(cat);

        InitHangmanParts();
        UpdateLivesText();
        GameStatus = "Choose a category and press New Game.";
    }

    public void SetInitialCategory(string category)
    {
        if (category != null && Categories.Contains(category))
        {
            SelectedCategory = category;
            GameStatus = $"Category: {SelectedCategory}. Click New Game to start.";
        }
    }

    private void InitHangmanParts()
    {
        HangmanParts.Clear();
        string[] partNames = { "Head", "Body", "Left Arm", "Right Arm", "Left Leg", "Right Leg" };
        foreach (var name in partNames)
            HangmanParts.Add(new HangmanPartViewModel { Name = name, IsVisible = false });
    }

    private void InitLetters()
    {
        Letters.Clear();
        for (char c = 'A'; c <= 'Z'; c++)
        {
            Letters.Add(new LetterViewModel
            {
                Letter = c.ToString(),
                IsEnabled = true
            });
        }
    }

    private void SetCategory(string? category)
    {
        if (category == null) return;
        if (SelectedCategory != category)
        {
            SelectedCategory = category;
            Level = 0;
            StopTimer();
            IsGameActive = false;
            IsGameOver = false;
            Mistakes = 0;
            GameStatus = $"Category: {SelectedCategory}. Click New Game to start.";
            UpdateLivesText();
        }
    }

    public void StartNewGame()
    {
        StopTimer();
        Level = 0;
        StartLevel();
    }

    private void StartLevel()
    {
        _guessedLetters.Clear();
        Mistakes = 0;
        TimeRemaining = TimerSeconds;
        IsGameActive = true;
        IsGameOver = false;
        GameOverMessage = string.Empty;

        InitLetters();
        InitHangmanParts();
        UpdateLivesText();

        _currentWord = PickRandomWord();
        UpdateDisplayWord();
        UpdateGameStatus();

        StartTimer();
    }

    private string PickRandomWord()
    {
        List<string> pool;
        if (SelectedCategory == "All")
        {
            pool = _allWords.Values.SelectMany(v => v).ToList();
        }
        else
        {
            pool = _allWords.ContainsKey(SelectedCategory)
                ? _allWords[SelectedCategory]
                : _allWords.Values.SelectMany(v => v).ToList();
        }

        return pool.Count > 0 ? pool[_random.Next(pool.Count)] : "HANGMAN";
    }

    private void UpdateDisplayWord()
    {
        DisplayWord = string.Join(" ",
            _currentWord.Select(c => _guessedLetters.Contains(c) ? c.ToString() : "_"));
    }

    private void UpdateGameStatus()
    {
        GameStatus = $"Category: {SelectedCategory}  |  Level: {Level + 1}/{WinLevels}";
    }

    private void UpdateLivesText()
    {
        var used = new string('X', Mistakes);
        var left = new string('O', Math.Max(0, MaxMistakes - Mistakes));
        LivesText = string.Join(' ', (used + left).ToCharArray());
    }

    private void GuessLetter(string? letterStr)
    {
        if (!IsGameActive || string.IsNullOrEmpty(letterStr)) return;

        char letter = letterStr[0];
        if (_guessedLetters.Contains(letter)) return;

        _guessedLetters.Add(letter);

        var lvm = Letters.FirstOrDefault(l => l.Letter == letterStr);
        if (lvm != null) lvm.IsEnabled = false;

        if (_currentWord.Contains(letter))
        {
            UpdateDisplayWord();
            if (_currentWord.All(c => _guessedLetters.Contains(c)))
            {
                LevelWon();
            }
        }
        else
        {
            Mistakes++;
            UpdateLivesText();

            if (Mistakes <= HangmanParts.Count)
                HangmanParts[Mistakes - 1].IsVisible = true;

            if (Mistakes >= MaxMistakes)
            {
                GameLost($"You lost! The word was: {_currentWord}");
            }
        }
    }

    public void HandleKeyPress(char letter)
    {
        letter = char.ToUpper(letter);
        if (letter >= 'A' && letter <= 'Z' && IsGameActive)
        {
            GuessLetter(letter.ToString());
        }
    }

    private void LevelWon()
    {
        StopTimer();
        Level++;
        if (Level >= WinLevels)
        {
            IsGameActive = false;
            IsGameOver = true;
            GameOverMessage = "🎉 Congratulations! You won the game!";
            DataService.RecordGame(PlayerName, SelectedCategory, true);
        }
        else
        {
            GameOverMessage = $"✓ Word guessed! Moving to level {Level + 1}...";
            StartLevel();
        }
    }

    private void GameLost(string message)
    {
        StopTimer();
        IsGameActive = false;
        IsGameOver = true;
        GameOverMessage = message;
        UpdateLivesText();
        Level = 0;
        DataService.RecordGame(PlayerName, SelectedCategory, false);
    }

    private void StartTimer()
    {
        StopTimer();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            TimeRemaining--;
            if (TimeRemaining <= 0)
            {
                GameLost($"⏰ Time's up! The word was: {_currentWord}");
            }
        };
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
        _timer = null;
    }

    private void SaveCurrentGame()
    {
        if (!IsGameActive)
        {
            return;
        }

        SaveNameInput = $"save_{DateTime.Now:yyyyMMdd_HHmmss}";
        IsSaveDialogOpen = true;
    }

    private void ConfirmSave()
    {
        if (string.IsNullOrWhiteSpace(SaveNameInput) || !IsGameActive)
        {
            return;
        }

        var save = new GameSave
        {
            PlayerName = PlayerName,
            Category = SelectedCategory,
            Word = _currentWord,
            GuessedLetters = new List<char>(_guessedLetters),
            Mistakes = Mistakes,
            Level = Level,
            TimeRemaining = TimeRemaining,
            SaveName = SaveNameInput.Trim()
        };

        DataService.SaveGame(save);
        IsSaveDialogOpen = false;
        GameStatus = $"Game saved as '{save.SaveName}'.";
    }

    private void CancelSaveDialog()
    {
        IsSaveDialogOpen = false;
    }

    private void OpenSavedGame()
    {
        var saves = DataService.LoadSaves(PlayerName);
        if (saves.Count == 0)
        {
            GameStatus = "No saved games found for this player.";
            return;
        }

        SavedGames.Clear();
        foreach (var save in saves.OrderByDescending(s => s.SaveName))
        {
            SavedGames.Add(save);
        }

        SelectedSavedGame = SavedGames.FirstOrDefault();
        IsOpenDialogOpen = true;
    }

    private void LoadSelectedSave()
    {
        if (SelectedSavedGame == null)
        {
            return;
        }

        IsOpenDialogOpen = false;
        LoadGameState(SelectedSavedGame);
    }

    private void CloseOpenDialog()
    {
        IsOpenDialogOpen = false;
    }

    public void LoadGameState(GameSave save)
    {
        StopTimer();

        SelectedCategory = save.Category;
        _currentWord = save.Word;
        _guessedLetters.Clear();
        _guessedLetters.AddRange(save.GuessedLetters);
        Mistakes = save.Mistakes;
        Level = save.Level;
        TimeRemaining = save.TimeRemaining;
        IsGameActive = true;
        IsGameOver = false;
        GameOverMessage = string.Empty;

        InitLetters();
        InitHangmanParts();
        UpdateLivesText();

        foreach (var gl in _guessedLetters)
        {
            var lvm = Letters.FirstOrDefault(l => l.Letter == gl.ToString());
            if (lvm != null) lvm.IsEnabled = false;
        }

        for (int i = 0; i < Mistakes && i < HangmanParts.Count; i++)
            HangmanParts[i].IsVisible = true;

        UpdateDisplayWord();
        UpdateGameStatus();
        StartTimer();
    }

    private void Cancel()
    {
        StopTimer();
        BackToLogin?.Invoke();
    }

    partial void OnIsGameActiveChanged(bool value)
    {
        (SaveGameCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (ConfirmSaveCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnSaveNameInputChanged(string value)
    {
        (ConfirmSaveCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnIsSaveDialogOpenChanged(bool value)
    {
        (ConfirmSaveCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnSelectedSavedGameChanged(GameSave? value)
    {
        (LoadSelectedSaveCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }
}

public partial class LetterViewModel : ObservableObject
{
    [ObservableProperty] private string _letter = string.Empty;
    [ObservableProperty] private bool _isEnabled = true;
}

public partial class HangmanPartViewModel : ObservableObject
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private bool _isVisible;
}
