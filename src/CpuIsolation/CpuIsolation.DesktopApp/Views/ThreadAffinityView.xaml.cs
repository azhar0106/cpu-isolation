using System.Windows.Controls;

namespace CpuIsolation.DesktopApp.Views;

public partial class ThreadAffinityView : UserControl
{
    public ThreadAffinityView()
    {
        DataContext = new ThreadAffinityViewModel();
        InitializeComponent();
    }

    private void Selector_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        comboBox.SelectedValue = null;
    }
}