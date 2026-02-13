using System;
using System.Windows.Media;

namespace Telhai.DotNet.PlayerProject.Services;

public interface IAudioPlayerService
{
    MediaPlayer Player { get; }
    void Open(string filePath);
    void Play();
    void Pause();
    void Stop();
    void SetVolume(double volume);
    TimeSpan Position { get; set; }
    TimeSpan? Duration { get; }
}
