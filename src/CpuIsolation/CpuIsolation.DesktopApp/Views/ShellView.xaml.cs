using System.Windows.Controls;

namespace CpuIsolation.DesktopApp.Views;

public partial class ShellView : UserControl
{
    public ShellView()
    {
        DataContext = new ShellViewModel();
        InitializeComponent();
    }
}