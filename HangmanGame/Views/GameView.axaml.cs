using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using HangmanGame.ViewModels;

namespace HangmanGame.Views;

public partial class GameView : UserControl
{
    public GameView()
    {
        InitializeComponent();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (DataContext is not GameViewModel vm)
        {
            return;
        }

        if (e.Key is >= Key.A and <= Key.Z)
        {
            var guessedLetter = (char)('A' + (e.Key - Key.A));
            vm.HandleKeyPress(guessedLetter);
            e.Handled = true;
        }

        if (e.Key == Key.Escape)
        {
            if (vm.CancelCommand.CanExecute(null))
            {
                vm.CancelCommand.Execute(null);
            }

            e.Handled = true;
        }
    }
}

