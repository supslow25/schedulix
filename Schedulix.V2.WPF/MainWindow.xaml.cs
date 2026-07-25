using System.Windows;
using Schedulix.V2.WPF.ViewModels; // Nhớ thêm dòng using này

namespace Schedulix.V2.WPF;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Gắn ViewModel làm "bộ não" cho cửa sổ này
        DataContext = new LoginViewModel();
    }
}