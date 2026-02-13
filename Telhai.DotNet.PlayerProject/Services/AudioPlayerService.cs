using System;
using System.Windows.Media;

namespace Telhai.DotNet.PlayerProject.Services;

public class AudioPlayerService : IAudioPlayerService
{
    public MediaPlayer Player { get; } = new MediaPlayer();

    public void Open(string filePath)
    {
        Player.Open(new Uri(filePath));
    }

    public void Play() => Player.Play();
    public void Pause() => Player.Pause();
    public void Stop() => Player.Stop();

    public void SetVolume(double volume) => Player.Volume = Math.Clamp(volume, 0.0, 1.0);

    public TimeSpan Position
    {
        get => Player.Position;
        set => Player.Position = value;
    }

    public TimeSpan? Duration
        => Player.NaturalDuration.HasTimeSpan ? Player.NaturalDuration.TimeSpan : null;
}
