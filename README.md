## Krynetic Plugin System

Reference this package to create plugins for Krynetic Database. Place the
compiled `*.Plugin.dll` in the server's working directory.

## Functions

```csharp
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(HelloPlugin))]

[Plugin("hello", Description = "Example function")]
public static class HelloPlugin
{
    [PluginFunction("Hello")]
    public static string Hello() => "Hello";
}
```

## Unified plugins

A plugin can expose functions, mounted data, or both. Constructor injection
provides `IKryneticStore` from the hosting database. Additional services can
be supplied by the host's service provider.

```csharp
using System.ComponentModel;
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(WeatherPlugin))]

[Plugin("weather", MountPath = "/weather")]
public sealed class WeatherPlugin(IKryneticStore store) : INotifyPropertyChanged
{
    [PluginOption]
    public string City { get; set; } = "Stockholm";

    [PluginOption]
    public int RefreshSeconds { get; set; } = 300;

    private double _temperature;
    public double Temperature
    {
        get => _temperature;
        private set
        {
            if (_temperature == value) return;
            _temperature = value;
            PropertyChanged?.Invoke(this, new(nameof(Temperature)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    [PluginFunction("RefreshWeather")]
    public void Refresh()
        => Temperature = store.GetData<double>("/sensors/outdoor/temperature");
}
```

```bash
krynetic --plugin-config weather City Stockholm \
  --plugin-config weather RefreshSeconds 60 \
  --plugin-config weather MountPath /sensors/weather

krynetic --plugin-config weather Enabled false
```

`MountPath` is optional. Public properties, fields, dictionaries and collections
are projected recursively when mounted. Standard .NET change notifications
are tracked throughout the mounted graph. Mark configurable public setters
with `[PluginOption]`. Built-in options are `Enabled`, `MountPath` and
`MountReadOnly`.

A plugin instance is created per hosting store. Instance functions use that
same instance. Disposable plugins are disposed when the store shuts down.


### Store access

```csharp
if (store.TryGetValue<double>("/sensors/temperature", out var temperature))
    Console.WriteLine(temperature);

using var changes = store.Subscribe("/sensors", path => Console.WriteLine(path));
using var values = store.SubscribeObserver("/sensors/temperature").Subscribe(observer);

bool removed = store.RemoveData("/sensors/temperature");
CancellationToken shutdown = store.ShutdownToken;
```

Subscriptions must be disposed. `Subscribe` reports the changed path.
`SubscribeObserver` emits the watched path's value on changes, without an
initial emission. `ShutdownToken` is canceled when the store shuts down.
