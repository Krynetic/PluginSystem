## Krynetic Plugin System

Reference this package when creating plugins for Krynetic Database. Place the resulting `*.Plugin.dll` in the server's working directory.

## Functions

```csharp
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(HelloPlugin))]

[Plugin("Hello", Description = "Example plugin that says hello", Tags = ["example"])]
public static class HelloPlugin
{
    [PluginFunction("Hello")]
    public static string Hello() => "Hello";
}
```

## Live mounts

```csharp
using System.ComponentModel;
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(WeatherData))]

[PluginMount("weather", DefaultPath = "/weather")]
public sealed class WeatherData : INotifyPropertyChanged
{
    [PluginMountOption]
    public string City { get; set; } = "Stockholm";

    [PluginMountOption]
    public int RefreshSeconds { get; set; } = 300;

    public event PropertyChangedEventHandler? PropertyChanged;
    private double _temperature;
    public double Temperature
    {
        get => _temperature;
        set
        {
            if (_temperature == value) return;
            _temperature = value;
            PropertyChanged?.Invoke(this, new(nameof(Temperature)));
        }
    }
}
```

A mount can also implement `IDictionary<TKey, TValue>` or `IDictionary`. Collection and property notifications are forwarded for the mounted source. Public readable properties of object mounts are exposed as entries. Only public setters can be written through the database.

```bash
krynetic --mount-config weather Path /sensors/outdoor \
  --mount-config weather City Stockholm \
  --mount-config weather RefreshSeconds 60

krynetic --mount-config weather Enabled false
```

The stable identifier `weather` is used for configuration even when the path changes. `Enabled` and `Path` are built-in settings. Other settings require `[PluginMountOption]` on a public writable property. Mount classes require a public parameterless constructor. Mounted data remains in memory.


### Collection notifications

A source can implement `INotifyCollectionChanged` and expose an indexed
`IReadOnlyList<T>` property. The database discovers the list automatically.

```csharp
using System.Collections.Specialized;
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(SensorData))]

[PluginMount("sensors")]
public sealed class SensorData : INotifyCollectionChanged
{
    private readonly List<double> _readings = [];
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public IReadOnlyList<double> Readings => _readings;

    public void Add(double temperature)
    {
        _readings.Add(temperature);
        CollectionChanged?.Invoke(this, new(
            NotifyCollectionChangedAction.Add, temperature, _readings.Count - 1));
    }

    public void Clear()
    {
        _readings.Clear();
        CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Reset));
    }
}
```

The list is exposed at `/sensors/Readings`, with entries such as
`/sensors/Readings/0`. Collection changes are raised by the source. If an
object raises collection events for one collection property, the database
can associate those events with that property. With multiple collection
properties, raise events on the collection instances themselves.

