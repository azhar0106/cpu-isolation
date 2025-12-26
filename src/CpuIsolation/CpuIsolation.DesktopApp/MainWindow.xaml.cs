using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

using CpuIsolation.Core;

namespace CpuIsolation.DesktopApp;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        Instance = this;

        var title = Constants.AppTitle;
        if (AdminHelper.IsRunningAsAdministrator())
        {
            title += " (Administrator)";
        }

        Title = title;

        InitializeComponent();
    }

    public static MainWindow Instance { get; private set; } = null!;
}