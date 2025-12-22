using System.Collections.ObjectModel;
using System.Windows.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.Core;
using CpuIsolation.DesktopApp.Helpers;

namespace CpuIsolation.DesktopApp.Views;

public partial class ThreadAffinityViewModel : ObservableObject
{
    private readonly ThreadAffinityHelper _threadAffinityHelper;
    private readonly DispatcherTimer _timer;
    public ObservableCollection<AffinityThread> AffinityThreads { get; set; } = new();

    public ThreadAffinityViewModel()
    {
        _threadAffinityHelper = new ThreadAffinityHelper(Environment.ProcessorCount);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _timer.Tick += (s, e) =>
        {
            foreach (var thread in AffinityThreads)
            {
                thread.UpdateLatency();
            }
        };

        foreach (var _ in Enumerable.Range(0, 5))
        {
            AddThread();
            AffinityThreads.Last().AffinityCpus.First().IsSelected = true;
        }

        _timer.Start();
    }

    [RelayCommand]
    private void AddThread()
    {
        int index = AffinityThreads.Count == 0 ? 0 : AffinityThreads.Select(t => t.ThreadIndex).Max() + 1;
        var threadState = new AffinityThread(index, _threadAffinityHelper, RemoveThread);
        AffinityThreads.Add(threadState);
    }

    private void RemoveThread(int index)
    {
        var threadState = AffinityThreads.FirstOrDefault(t => t.ThreadIndex == index);
        if (threadState != null)
        {
            threadState.StopCommand.Execute(null);
            AffinityThreads.Remove(threadState);
        }
    }
}