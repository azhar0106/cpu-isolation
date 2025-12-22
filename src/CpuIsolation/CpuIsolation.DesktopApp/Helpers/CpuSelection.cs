using CommunityToolkit.Mvvm.ComponentModel;

namespace CpuIsolation.DesktopApp.Helpers;

public partial class CpuSelection : ObservableObject
{
    private readonly Action<int> _selectionChangedCallback;
    public int CpuIndex { get; init; }

    [ObservableProperty] private string _displayText = string.Empty;
    [ObservableProperty] private bool _isSelected;

    public CpuSelection(Action<int> selectionChangedCallback)
    {
        _selectionChangedCallback = selectionChangedCallback;
    }

    partial void OnIsSelectedChanged(bool value) => _selectionChangedCallback(CpuIndex);
}