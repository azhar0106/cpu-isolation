using System.Windows.Controls;

namespace CpuIsolation.DesktopApp.Views;

public partial class ReserveCpuView : UserControl
{
    public ReserveCpuView()
    {
        DataContext = new ReserveCpuViewModel();
        InitializeComponent();
    }
}