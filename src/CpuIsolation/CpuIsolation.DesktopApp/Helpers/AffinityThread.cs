using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.Core;

// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace CpuIsolation.DesktopApp.Helpers;

public partial class AffinityThread : ObservableObject
{
    private readonly ThreadAffinityHelper _helper;
    private readonly Action<int> _removeCallback;
    private Thread? _thread;
    private volatile bool _stop;
    private double _latency;
    private readonly double _decayFactor = 0.99999;

    public int ThreadIndex { get; }
    public string DisplayText { get; }
    public string DisplayLatency { get; private set; }

    [ObservableProperty] private List<CpuSelection> _affinityCpus;

    public string AffinityText { get; private set; } = string.Empty;

    [ObservableProperty] public string _currentAffinityText = string.Empty;

    public AffinityThread(int index, ThreadAffinityHelper helper, Action<int> removeCallback)
    {
        _helper = helper;
        _removeCallback = removeCallback;
        _affinityCpus = GetAffinityCpus();

        ThreadIndex = index;
        DisplayText = $"Thread {index:D2}";
        UpdateLatency();
    }

    private List<CpuSelection> GetAffinityCpus()
    {
        return Enumerable.Range(0, _helper.CpuCount)
            .Select(i =>
                new CpuSelection(_ => SetAffinityText())
                {
                    CpuIndex = i, DisplayText = $"CPU {i:D2}", IsSelected = false
                })
            .ToList();
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (_thread is not null)
        {
            return;
        }

        _thread = new Thread(ThreadProc) { IsBackground = true };
        _thread.Start();

        StartCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }

    private bool CanStart() => _thread is null;

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        if (_thread is null)
        {
            return;
        }

        _stop = true;
        _thread.Join();
        _thread = null;
        _stop = false;

        StopCommand.NotifyCanExecuteChanged();
        StartCommand.NotifyCanExecuteChanged();
    }

    private bool CanStop() => _thread is not null;

    [RelayCommand]
    private void Remove()
    {
        Stop();
        _removeCallback(ThreadIndex);
    }

    // ReSharper disable once UnusedMember.Local
    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnAffinityCpusChanged(List<CpuSelection> value)
    {
        SetAffinityText();
    }

    [MemberNotNull(nameof(DisplayLatency))]
    public void UpdateLatency()
    {
        var latency = _latency;
        var latencyNanoSec = latency / Stopwatch.Frequency * 1_000_000_000;
        DisplayLatency = $"{latencyNanoSec.ToString("000,000,000,000.00", CultureInfo.InvariantCulture)} ns";

        OnPropertyChanged(nameof(DisplayLatency));
    }

    private void SetAffinityText()
    {
        int[]? selectedCpus = GetSelectedCpus();
        AffinityText = GetAffinityText(selectedCpus);
        OnPropertyChanged(nameof(AffinityText));
    }

    private int[]? GetSelectedCpus()
    {
        var selectedIndices = AffinityCpus.Where(c => c.IsSelected).Select(c => c.CpuIndex).ToArray();
        return selectedIndices.Length == 0 ? null : selectedIndices;
    }

    private string GetAffinityText(int[]? cpus)
    {
        return (cpus is null || cpus.Length == 0)
            ? "No Affinity"
            : string.Join(", ", cpus);
    }

    private void ThreadProc(object? state)
    {
        var cpuIndices = GetSelectedCpus();
        if (cpuIndices is not null && cpuIndices.Length > 0)
        {
            _helper.SetAffinityOfCurrentThread(cpuIndices);
        }

        var currentAffinity = _helper.GetAffinityOfCurrentThread();
        var currentAffinityText = $"TA: {GetAffinityText(currentAffinity)}";
        Application.Current.Dispatcher.Invoke(() =>
        {
            CurrentAffinityText = currentAffinityText;
        });

        var previousTimestamp = Stopwatch.GetTimestamp();
        while (!_stop)
        {
            var currentTimestamp = Stopwatch.GetTimestamp();
            var latency = currentTimestamp - previousTimestamp;
            var decayedLatency = _latency * _decayFactor;
            _latency = Math.Max(latency, decayedLatency);
            previousTimestamp = currentTimestamp;
        }
    }
}