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

A plugin can expose functions and live data, and receive all three host services
through its constructor. This clock publishes the current UTC time and a
bounded collection of recent ticks.

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using Krynetic.Database.PluginSystem;
using Microsoft.Extensions.Logging;

[module: PluginExport(typeof(ClockPlugin))]

[Plugin("clock", MountPath = "/clock")]
public sealed class ClockPlugin : INotifyPropertyChanged, IDisposable
{
    private readonly IKryneticStore _store;
    private readonly IPluginContext _context;
    private readonly IKryneticPath _paths;
    private readonly IDisposable _subscription;
    private readonly Timer _timer;
    private readonly object _gate = new();
    private bool _disposed;
    private string _label = "UTC clock";
    private string _utcTime = DateTimeOffset.UtcNow.ToString("O");

    [PluginOption, Required, StringLength(64)]
    public string Label
    {
        get => _label;
        set
        {
            if (_label == value) return;
            _label = value;
            PropertyChanged?.Invoke(this, new(nameof(Label)));
        }
    }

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

    public ClockTicks Ticks { get; } = new();
    public event PropertyChangedEventHandler? PropertyChanged;

    public ClockPlugin(IKryneticStore store, IPluginContext context, IKryneticPath paths,
        ILogger<ClockPlugin> logger)
    {
        logger.LogInformation("Initializing clock plugin");
        _store = store;
        _context = context;
        _paths = paths;
        _subscription = store.Subscribe("/settings/clock/label", _ => UpdateLabel());
        UpdateLabel();
        _timer = new Timer(Tick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void UpdateLabel()
    {
        if (_store.TryGetValue<string>("/settings/clock/label", out var label))
            Label = label;
    }

    private void Tick(object? state)
    {
        lock (_gate)
        {
            if (_disposed || _store.ShutdownToken.IsCancellationRequested) return;
            var time = DateTimeOffset.UtcNow.ToString("O");
            UtcTime = time;
            Ticks.Add(time);
        }
    }

    [PluginFunction("ClockSummary")]
    public string Summary() => $"{Label}: {UtcTime}";

    [PluginFunction("ClockTimePath")]
    public string TimePath() => _paths.PathCombine(_context.MountPath, "UtcTime");

    public void Dispose()
    {
        lock (_gate) _disposed = true;
        _timer.Dispose();
        _subscription.Dispose();
    }
}

public sealed class ClockTicks : IReadOnlyList<string>, INotifyCollectionChanged
{
    private volatile string[] _items = Array.Empty<string>();
    public int Count => _items.Length;
    public string this[int index] => _items[index];
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    internal void Add(string time)
    {
        if (_items.Length == 60)
        {
            _items = Array.Empty<string>();
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Reset));
        }

        var items = _items;
        var next = new string[items.Length + 1];
        Array.Copy(items, next, items.Length);
        next[^1] = time;
        _items = next;
        CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Add, time, items.Length));
    }

    public IEnumerator<string> GetEnumerator() =>
        ((IEnumerable<string>)_items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
```

`UtcTime` changes raise `INotifyPropertyChanged`. `Ticks` implements
`INotifyCollectionChanged` and resets after 60 entries. The database tracks
both through the mounted object graph.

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

using var times = store.Subscribe<string>(
    "/clock/UtcTime", time => Console.WriteLine(time), emitInitialValue: true);

using var changes = store.Subscribe("/clock", path => Console.WriteLine(path));
using var values = store.SubscribeObserver("/clock/UtcTime").Subscribe(observer);

bool removed = store.RemoveData("/temporary/clock");
CancellationToken shutdown = store.ShutdownToken;
```

Subscriptions must be disposed. `Subscribe` reports the changed path.
`Subscribe<T>` skips missing or incompatible values. Set `emitInitialValue`
to `true` to receive the current value on subscription. `SubscribeObserver`
emits the watched path's value on changes, without an initial emission. `ShutdownToken` is canceled when the store shuts down.

### Plugin context and paths

The clock uses `IPluginContext.MountPath` and `IKryneticPath.PathCombine` to
resolve its time path. The context also exposes `Name`. Reading `MountPath`
without a configured mount throws `InvalidOperationException`.

`IKryneticPath` also provides `PathParent`, `PathChild`, `PathParts`,
`PathParentAndIdentifier`, `PathCombineRange`, `TryGetPathParts` and
`PathDepth`. Range end indices are exclusive. `TryGetPathParts` returns all
segments and the requested prefix when enough segments exist.

### Validation and logging

Public property validation attributes from `System.ComponentModel.DataAnnotations`
are evaluated after options are applied and before mounting. Class-level
attributes and `IValidatableObject` are supported through standard .NET
object validation. Invalid plugins fail registration with validation messages.
Validation runs on defaults as well as configured values.

The host can inject `ILogger<T>`, `ILogger` or `ILoggerFactory`. Loggers use
the host's logging factory when no service override is registered. Reference
`Microsoft.Extensions.Logging.Abstractions` in your plugin project to use
the logging interfaces.

## Examples

The [Examples solution](Examples/Examples.slnx) contains two plugin projects.

- [Clock](Examples/Clock.Plugin/ClockPlugin.cs) publishes the current UTC time at `/clock/Time`.
- [File monitor](Examples/FileMonitor.Plugin/FileMonitorPlugin.cs) demonstrates file watching, options, validation, logging and typed subscriptions.

Build both with `dotnet build Examples/Examples.slnx`.

Examples reference the published NuGet package by default. To build against
the source project in this repository, use `dotnet build Examples/Examples.slnx -p:Local=true`.
