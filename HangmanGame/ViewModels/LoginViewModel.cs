using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HangmanGame.Models;
using HangmanGame.Services;

namespace HangmanGame.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    [ObservableProperty] private string _newUserName = string.Empty;
    [ObservableProperty] private string _newUserImagePath = string.Empty;
    [ObservableProperty] private User? _selectedUser;
    [ObservableProperty] private bool _isUserSelected;
    [ObservableProperty] private AvatarOption? _selectedAvatar;
    [ObservableProperty] private string _avatarSelectionMessage = "Select an avatar to continue.";

    public ObservableCollection<User> Users { get; } = new();
    public ObservableCollection<AvatarOption> PredefinedImages { get; } = new();

    public event Action<User>? PlayRequested;
    public event Action? ExitRequested;

    public ICommand CreateUserCommand { get; }
    public ICommand DeleteUserCommand { get; }
    public ICommand PlayCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand SelectPredefinedImageCommand { get; }

    public LoginViewModel()
    {
        CreateUserCommand = new RelayCommand(CreateUser, CanCreateUser);
        DeleteUserCommand = new RelayCommand(DeleteUser, () => IsUserSelected);
        PlayCommand = new RelayCommand(Play, () => IsUserSelected);
        ExitCommand = new RelayCommand(() => ExitRequested?.Invoke());
        SelectPredefinedImageCommand = new RelayCommand<AvatarOption>(SelectPredefinedImage);

        LoadUsers();
        LoadPredefinedImages();
    }

    partial void OnSelectedUserChanged(User? value)
    {
        IsUserSelected = value != null;
        (DeleteUserCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (PlayCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnNewUserNameChanged(string value)
    {
        (CreateUserCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnNewUserImagePathChanged(string value)
    {
        (CreateUserCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnSelectedAvatarChanged(AvatarOption? value)
    {
        foreach (var avatarOption in PredefinedImages)
        {
            avatarOption.IsSelected = false;
        }

        if (value != null)
        {
            value.IsSelected = true;
            NewUserImagePath = value.FilePath;
            AvatarSelectionMessage = "Avatar selected.";
        }
        else
        {
            NewUserImagePath = string.Empty;
            AvatarSelectionMessage = "Select an avatar to continue.";
        }

        (CreateUserCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    private bool CanCreateUser()
    {
        return !string.IsNullOrWhiteSpace(NewUserName) &&
               !NewUserName.Contains(' ') &&
               SelectedAvatar != null &&
               !Users.Any(u => u.Name.Equals(NewUserName, StringComparison.OrdinalIgnoreCase));
    }

    private void CreateUser()
    {
        if (!CanCreateUser())
        {
            AvatarSelectionMessage = "Select an avatar before creating a player.";
            return;
        }

        var trimmedName = NewUserName.Trim();
        var sourcePath = DataService.ResolveToAbsolutePath(NewUserImagePath);
        var importedPath = string.IsNullOrWhiteSpace(NewUserImagePath)
            ? string.Empty
            : DataService.ImportAvatar(sourcePath, trimmedName);

        if (string.IsNullOrWhiteSpace(importedPath) && File.Exists(sourcePath))
        {
            importedPath = NewUserImagePath;
        }

        var user = new User
        {
            Name = trimmedName,
            ImagePath = importedPath
        };

        DataService.AddUser(user);
        Users.Add(user);
        NewUserName = string.Empty;
        NewUserImagePath = string.Empty;
        foreach (var avatarOption in PredefinedImages)
        {
            avatarOption.IsSelected = false;
        }
        SelectedAvatar = null;
        AvatarSelectionMessage = "Select an avatar to continue.";
    }

    private void DeleteUser()
    {
        if (SelectedUser == null) return;
        DataService.DeleteUser(SelectedUser.Name);
        Users.Remove(SelectedUser);
        SelectedUser = null;
    }

    private void Play()
    {
        if (SelectedUser != null)
            PlayRequested?.Invoke(SelectedUser);
    }

    private void SelectPredefinedImage(AvatarOption? avatar)
    {
        SelectedAvatar = avatar;
    }

    private void LoadUsers()
    {
        Users.Clear();
        foreach (var u in DataService.LoadUsers())
            Users.Add(u);
    }

    private void LoadPredefinedImages()
    {
        var imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "Avatars");
        if (!Directory.Exists(imagesDir))
        {
            Directory.CreateDirectory(imagesDir);
        }

        if (!Directory.Exists(imagesDir))
        {
            Directory.CreateDirectory(imagesDir);
            return;
        }

        foreach (var f in Directory.GetFiles(imagesDir, "*.*")
                     .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var bitmap = new Bitmap(f);
                var relativePath = Path.GetRelativePath(AppDomain.CurrentDomain.BaseDirectory, f);
                PredefinedImages.Add(new AvatarOption(relativePath, bitmap));
            }
            catch
            {
            }
        }
    }
}



public partial class AvatarOption : ObservableObject
{
    public string FilePath { get; }
    public Bitmap Image { get; }

    public AvatarOption(string filePath, Bitmap image)
    {
        FilePath = filePath;
        Image = image;
    }

    [ObservableProperty] private bool _isSelected;
}
