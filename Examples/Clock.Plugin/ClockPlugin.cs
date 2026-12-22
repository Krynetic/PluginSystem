using System.ComponentModel;
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(Krynetic.Examples.Clock.ClockPlugin))]

namespace Krynetic.Examples.Clock;

[Plugin("clock", MountPath = "/clock", Description = "Current UTC time")]
public sealed class ClockPlugin : INotifyPropertyChanged, IDisposable
{
    private readonly object _gate = new();
    private readonly Timer _timer;
    private DateTimeOffset _time = DateTimeOffset.UtcNow;
    private bool _disposed;

    public DateTimeOffset Time
    {
        get { lock (_gate) return _time; }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ClockPlugin()
    {
        _timer = new Timer(Tick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void Tick(object? state)
    {
        lock (_gate)
        {
            if (_disposed) return;

            _time = DateTimeOffset.UtcNow;
            PropertyChanged?.Invoke(this, new(nameof(Time)));
        }
    }

    [PluginFunction("ClockTime")]
    public DateTimeOffset GetTime() => Time;

    public void Dispose()
    {
        lock (_gate) _disposed = true;
        _timer.Dispose();
    }
}
