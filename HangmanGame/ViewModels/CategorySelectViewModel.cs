using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using HangmanGame.Models;
using HangmanGame.Services;

namespace HangmanGame.ViewModels;

public partial class CategorySelectViewModel : ViewModelBase
{
    [ObservableProperty] private string _playerName = string.Empty;
    [ObservableProperty] private string _selectedCategory = "All";
    [ObservableProperty] private User? _currentUser;

    public ObservableCollection<string> Categories { get; } = new();
    
    public event System.Action<User, string>? StartGameRequested;
    public event System.Action? BackRequested;

    public ICommand SelectCategoryCommand { get; }
    public ICommand StartGameCommand { get; }
    public ICommand BackCommand { get; }

    public CategorySelectViewModel()
    {
        SelectCategoryCommand = new RelayCommand<string>(SelectCategory);
        StartGameCommand = new RelayCommand(StartGame);
        BackCommand = new RelayCommand(() => BackRequested?.Invoke());

        var allWords = DataService.LoadWords();
        Categories.Add("All");
        foreach (var cat in allWords.Keys.OrderBy(k => k))
            Categories.Add(cat);
    }

    public void SetUser(User user)
    {
        CurrentUser = user;
        PlayerName = user.Name;
        SelectedCategory = "All";
    }

    private void SelectCategory(string? category)
    {
        if (category != null)
            SelectedCategory = category;
    }

    private void StartGame()
    {
        if (CurrentUser != null)
            StartGameRequested?.Invoke(CurrentUser, SelectedCategory);
    }
}
