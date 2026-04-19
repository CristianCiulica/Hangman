using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HangmanGame.Services;

namespace HangmanGame.ViewModels;

public partial class StatisticsViewModel : ViewModelBase
{
    public ObservableCollection<StatRow> Rows { get; } = new();
    public event System.Action? BackRequested;

    [ObservableProperty] private int _totalGamesPlayed;
    [ObservableProperty] private int _totalGamesWon;

    public ICommand BackCommand { get; }

    public StatisticsViewModel()
    {
        BackCommand = new RelayCommand(() => BackRequested?.Invoke());
        LoadStats();
    }

    private void LoadStats()
    {
        Rows.Clear();
        var allStats = DataService.LoadAllStats();
        foreach (var ps in allStats.OrderBy(p => p.PlayerName))
        {
            foreach (var cat in ps.Categories.OrderBy(c => c.Key))
            {
                var played = cat.Value.GamesPlayed;
                var won = cat.Value.GamesWon;
                var rate = played > 0 ? (int)Math.Round((double)won / played * 100) : 0;

                Rows.Add(new StatRow
                {
                    Player = ps.PlayerName,
                    Category = cat.Key,
                    GamesPlayed = played,
                    GamesWon = won,
                    WinRate = rate
                });
            }
        }

        TotalGamesPlayed = Rows.Sum(r => r.GamesPlayed);
        TotalGamesWon = Rows.Sum(r => r.GamesWon);
    }
}

public partial class StatRow : ObservableObject
{
    [ObservableProperty] private string _player = string.Empty;
    [ObservableProperty] private string _category = string.Empty;
    [ObservableProperty] private int _gamesPlayed;
    [ObservableProperty] private int _gamesWon;
    [ObservableProperty] private int _winRate;
}
