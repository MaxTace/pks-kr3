using System.Windows;
using Http.ViewModels;

namespace Http;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        try
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing application: {ex.Message}\n\n{ex.StackTrace}",
                "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
            throw;
        }
    }
}