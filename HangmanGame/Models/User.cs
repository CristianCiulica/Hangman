using System;
using System.IO;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using HangmanGame.Services;

namespace HangmanGame.Models;

public class User
{
    public string Name { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;

    [JsonIgnore]
    public string ResolvedImagePath => DataService.ResolveExistingAvatarPath(ImagePath);

    [JsonIgnore]
    public Bitmap? AvatarImage
    {
        get
        {
            var resolved = ResolvedImagePath;
            if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved))
            {
                return null;
            }

            try
            {
                return new Bitmap(resolved);
            }
            catch
            {
                return null;
            }
        }
    }
}
