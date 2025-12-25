using System.Windows.Controls;

namespace CpuIsolation.DesktopApp.Views;

public partial class CpuProbeView : UserControl
{
    public CpuProbeView()
    {
        DataContext = new CpuProbeViewModel();
        InitializeComponent();
    }
}