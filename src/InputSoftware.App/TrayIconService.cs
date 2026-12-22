using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;
using MenuItem = System.Windows.Forms.ToolStripMenuItem;

namespace InputSoftware.App;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly MainWindow _window;
    private readonly MainViewModel _viewModel;
    private readonly MenuItem _toggleItem;
    private readonly MenuItem _autoStartItem;
    private bool _balloonShown;

    public TrayIconService(MainWindow window, MainViewModel viewModel)
    {
        _window = window;
        _viewModel = viewModel;

        var iconUri = new Uri("pack://application:,,,/Assets/icon.ico");
        var stream = Application.GetResourceStream(iconUri)?.Stream;

        var openItem = new MenuItem("Abrir Enjoy Pad");
        openItem.Click += (_, _) => ShowWindow();

        _toggleItem = new MenuItem();
        _toggleItem.Click += (_, _) => _viewModel.ToggleCommand.Execute(null);

        _autoStartItem = new MenuItem("Iniciar com o Windows") { CheckOnClick = true, Checked = AutoStartHelper.IsEnabled() };
        _autoStartItem.Click += (_, _) => AutoStartHelper.SetEnabled(_autoStartItem.Checked);

        var exitItem = new MenuItem("Sair");
        exitItem.Click += (_, _) => ExitApplication();

        var menu = new ContextMenuStrip();
        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_toggleItem);
        menu.Items.Add(_autoStartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);
        menu.Opening += (_, _) => UpdateToggleText();

        _notifyIcon = new NotifyIcon
        {
            Icon = stream is not null ? new System.Drawing.Icon(stream) : System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "Enjoy Pad — GameSir Nova Lite 2",
            ContextMenuStrip = menu,
        };
        _notifyIcon.DoubleClick += (_, _) => ShowWindow();

        UpdateToggleText();
    }

    private void UpdateToggleText()
        => _toggleItem.Text = _viewModel.IsRunning ? "Desativar configuração" : "Ativar configuração";

    private void ShowWindow()
    {
        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    public void MinimizeToTray()
    {
        _window.Hide();
        if (!_balloonShown)
        {
            _notifyIcon.ShowBalloonTip(2500, "Enjoy Pad", "O programa continua rodando na bandeja do sistema.", ToolTipIcon.Info);
            _balloonShown = true;
        }
    }

    private void ExitApplication()
    {
        _window.IsExiting = true;
        _notifyIcon.Visible = false;
        Application.Current.Shutdown();
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
