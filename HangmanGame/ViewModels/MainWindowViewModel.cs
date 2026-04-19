using CommunityToolkit.Mvvm.ComponentModel;
using HangmanGame.Models;
using HangmanGame.Services;

namespace HangmanGame.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private ViewModelBase _currentView;
    private User? _currentUser;

    public MainWindowViewModel()
    {
        var loginVm = CreateLoginViewModel();
        _currentView = loginVm;
    }

    private LoginViewModel CreateLoginViewModel()
    {
        var loginVm = new LoginViewModel();
        loginVm.PlayRequested += OnPlayRequested;
        loginVm.ExitRequested += OnExitRequested;
        return loginVm;
    }

    private void OnPlayRequested(User user)
    {
        _currentUser = user;
        var categoryVm = new CategorySelectViewModel();
        categoryVm.SetUser(user);
        categoryVm.StartGameRequested += (selectedUser, selectedCategory) =>
        {
            StartGame(selectedUser, selectedCategory);
        };
        categoryVm.BackRequested += () =>
        {
            CurrentView = CreateLoginViewModel();
        };
        CurrentView = categoryVm;
    }

    private void StartGame(User user, string category)
    {
        var gameVm = new GameViewModel(user);
        gameVm.SetInitialCategory(category);
        gameVm.BackToLogin += () =>
        {
            OnPlayRequested(user);
        };
        gameVm.ShowStatisticsRequested += () =>
        {
            var statsVm = new StatisticsViewModel();
            statsVm.BackRequested += () =>
            {
                if (user == null)
                {
                    CurrentView = CreateLoginViewModel();
                    return;
                }

                OnPlayRequested(user);
            };
            CurrentView = statsVm;
        };

        CurrentView = gameVm;
    }

    private void OnExitRequested()
    {
        System.Environment.Exit(0);
    }
}
