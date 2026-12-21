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
using System;
using System.ComponentModel;
using System.Threading;
using Krynetic.Database.PluginSystem;

[module: PluginExport(typeof(ClockPlugin))]

[Plugin("clock", MountPath = "/clock")]
public sealed class ClockPlugin : INotifyPropertyChanged, IDisposable
{
    private readonly Timer _timer;
    private string _utcTime = DateTimeOffset.UtcNow.ToString("O");

    [PluginOption]
    public string Label { get; set; } = "UTC clock";

    public string UtcTime
    {
        get => _utcTime;
        private set
        {
            if (_utcTime == value) return;
            _utcTime = value;
            PropertyChanged?.Invoke(this, new(nameof(UtcTime)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ClockPlugin()
    {
        _timer = new Timer(_ => UtcTime = DateTimeOffset.UtcNow.ToString("O"),
            null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    [PluginFunction("ClockSummary")]
    public string ClockSummary() => $"{Label}: {UtcTime}";

    public void Dispose() => _timer.Dispose();
}
```

```bash
krynetic --plugin-config clock Label UTC \
  --plugin-config clock MountPath /system/clock

krynetic --plugin-config clock Enabled false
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
if (store.TryGetValue<string>("/clock/UtcTime", out var time))
    Console.WriteLine(time);

using var changes = store.Subscribe("/clock", path => Console.WriteLine(path));
using var values = store.SubscribeObserver("/clock/UtcTime").Subscribe(observer);

bool removed = store.RemoveData("/temporary/clock");
CancellationToken shutdown = store.ShutdownToken;
```

Subscriptions must be disposed. `Subscribe` reports the changed path.
`SubscribeObserver` emits the watched path's value on changes, without an
initial emission. `ShutdownToken` is canceled when the store shuts down.

### Plugin context and paths

The following alternative plugin illustrates injecting `IPluginContext` and
`IKryneticPath` into a constructor.
The context contains the plugin identifier and the configured mount path,
including any host override. Reading `MountPath` for an unmounted plugin
throws `InvalidOperationException`. Plugins that do not need a mount can
still use the context and path service.

```csharp
[Plugin("clock", MountPath = "/clock")]
public sealed class ClockPathsPlugin(IPluginContext context, IKryneticPath paths)
{
    [PluginFunction("ClockTimePath")]
    public string TimePath() => paths.PathCombine(context.MountPath, "UtcTime");
}
```

`IKryneticPath` exposes `PathCombine`, `PathParent`, `PathChild`, `PathParts` and
`PathParentAndIdentifier`, `PathCombineRange`, `TryGetPathParts` and `PathDepth`.
Range end indices are exclusive. `TryGetPathParts` returns all segments and
an optional prefix containing the requested number of segments.
