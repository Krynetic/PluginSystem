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
public sealed class WeatherPlugin : INotifyPropertyChanged, IDisposable
{
    private readonly IKryneticStore _store;
    private readonly IDisposable _subscription;
    private double? _temperature;

    [PluginOption]
    public string City { get; set; } = "Stockholm";

    public double? Temperature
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

    public WeatherPlugin(IKryneticStore store)
    {
        _store = store;
        _subscription = store.Subscribe("/sensors/outdoor/temperature", _ => UpdateTemperature());
        UpdateTemperature();
    }

    private void UpdateTemperature()
        => Temperature = _store.TryGetValue<double>("/sensors/outdoor/temperature", out var value)
            ? value : null;

    [PluginFunction("WeatherSummary")]
    public string WeatherSummary()
        => Temperature is double value ? $"{City}: {value:F1} °C" : $"{City}: unavailable";

    public void Dispose() => _subscription.Dispose();
}
```

```bash
krynetic --plugin-config weather City Stockholm \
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

### Plugin context and paths

Inject `IPluginContext` and `IKryneticPath` into a plugin constructor.
The context contains the plugin identifier and the configured mount path,
including any host override. Reading `MountPath` for an unmounted plugin
throws `InvalidOperationException`. Plugins that do not need a mount can
still use the context and path service.

```csharp
[Plugin("weather", MountPath = "/weather")]
public sealed class WeatherPlugin(IPluginContext context, IKryneticPath paths)
{
    [PluginFunction("WeatherCityPath")]
    public string CityPath() => paths.PathCombine(context.MountPath, "City");
}
```

`IKryneticPath` exposes `PathCombine`, `PathParent`, `PathChild`, `PathParts` and
`PathParentAndIdentifier`, `PathCombineRange`, `TryGetPathParts` and `PathDepth`.
Range end indices are exclusive. `TryGetPathParts` returns all segments and
an optional prefix containing the requested number of segments.
