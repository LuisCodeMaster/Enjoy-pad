using System.Windows;
using System.Windows.Controls;

namespace InputSoftware.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly TrayIconService _tray;

    public bool IsExiting { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _tray = new TrayIconService(this, _viewModel);

        Closing += (_, e) =>
        {
            if (!IsExiting)
            {
                e.Cancel = true;
                _tray.MinimizeToTray();
            }
            else if (_viewModel.IsRunning)
            {
                _viewModel.StopCommand.Execute(null);
            }
        };

        Closed += (_, _) => _tray.Dispose();
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnProfileSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { SelectedItem: string name })
            _viewModel.LoadProfileCommand.Execute(name);
    }
}
