using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Krynetic.Database.PluginSystem;
using Microsoft.Extensions.Logging;

[module: PluginExport(typeof(Krynetic.Examples.FileMonitor.FileMonitorPlugin))]

namespace Krynetic.Examples.FileMonitor;

[Plugin("files", MountPath = "/files", Description = "Monitors file creation")]
public sealed class FileMonitorPlugin : INotifyPropertyChanged, IDisposable
{
    private readonly IPluginContext _context;
    private readonly IKryneticPath _paths;
    private readonly ILogger<FileMonitorPlugin> _logger;
    private readonly IDisposable _subscription;
    private readonly object _gate = new();

    private FileSystemWatcher? _watcher;
    private string? _lastFile;
    private int? _limitOverride;
    private bool _disposed;

    [PluginOption, Required]
    public string WatchDirectory { get; set; } = ".";

    [PluginOption, Range(1, 1000)]
    public int HistoryLimit { get; set; } = 100;

    public bool IsWatching
    {
        get { lock (_gate) return _watcher is not null; }
    }

    public string? LastFile
    {
        get { lock (_gate) return _lastFile; }
    }

    public FileHistory RecentFiles { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public FileMonitorPlugin(
        IKryneticStore store,
        IPluginContext context,
        IKryneticPath paths,
        ILogger<FileMonitorPlugin> logger)
    {
        _context = context;
        _paths = paths;
        _logger = logger;

        _subscription = store.Subscribe<int>(
            "/settings/files/historyLimit",
            limit =>
            {
                if (limit is >= 1 and <= 1000)
                    lock (_gate) _limitOverride = limit;
            },
            emitInitialValue: true);
    }

    // Start explicitly after the host has applied and validated plugin options.
    [PluginFunction("FilesStart")]
    public void Start()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_watcher is not null) return;

            var watcher = new FileSystemWatcher(WatchDirectory)
            {
                NotifyFilter = NotifyFilters.FileName,
                IncludeSubdirectories = false
            };

            watcher.Created += OnFileCreated;
            watcher.Error += OnError;
            _watcher = watcher;

            try
            {
                watcher.EnableRaisingEvents = true;
            }
            catch
            {
                _watcher = null;
                watcher.Dispose();
                throw;
            }

            PropertyChanged?.Invoke(this, new(nameof(IsWatching)));
            _logger.LogInformation("Watching {Directory}", WatchDirectory);
        }
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        lock (_gate)
        {
            if (_disposed || sender != _watcher) return;

            _lastFile = e.Name;
            PropertyChanged?.Invoke(this, new(nameof(LastFile)));
            RecentFiles.Add(e.FullPath, _limitOverride ?? HistoryLimit);
            _logger.LogInformation("File created: {File}", e.FullPath);
        }
    }

    private void OnError(object sender, ErrorEventArgs e)
        => _logger.LogError(e.GetException(), "File watcher error");

    [PluginFunction("FilesHistoryPath")]
    public string HistoryPath() =>
        _paths.PathCombine(_context.MountPath, nameof(RecentFiles));

    [PluginFunction("FilesStop")]
    public void Stop()
    {
        FileSystemWatcher? watcher;

        lock (_gate)
        {
            watcher = _watcher;
            if (watcher is null) return;

            _watcher = null;
            PropertyChanged?.Invoke(this, new(nameof(IsWatching)));
        }

        watcher.Dispose();
    }

    public void Dispose()
    {
        lock (_gate) _disposed = true;

        Stop();
        _subscription.Dispose();
    }
}

public sealed class FileHistory : IReadOnlyList<string>, INotifyCollectionChanged
{
    private volatile string[] _items = [];

    public int Count => _items.Length;
    public string this[int index] => _items[index];

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    internal void Add(string file, int limit)
    {
        var current = _items;

        if (current.Length >= limit)
        {
            _items = current[(current.Length - limit + 1)..];
            CollectionChanged?.Invoke(this,
                new(NotifyCollectionChangedAction.Reset));
            current = _items;
        }

        _items = [.. current, file];

        CollectionChanged?.Invoke(this,
            new(NotifyCollectionChangedAction.Add, file, current.Length));
    }

    public IEnumerator<string> GetEnumerator() =>
        ((IEnumerable<string>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
