using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows;
using Http.Models;
using Http.Services;

namespace Http.ViewModels;

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}

public class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly ServerService _serverService;
    private readonly ClientService _clientService;
    private readonly LoggingService _loggingService;
    private readonly AnalyticsService _analyticsService;

    private int _serverPort = 5000;
    private bool _isServerRunning;
    private string _clientUrl = "http://localhost:5000/";
    private string _clientMethod = "GET";
    private string _clientRequestBody = string.Empty;
    private string _clientResponse = string.Empty;
    private string _statusMessage = string.Empty;
    private ServerStatistics _statistics;
    private readonly List<string> _methods = new() { "GET", "POST" };

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainWindowViewModel()
    {
        _loggingService = new LoggingService();
        _analyticsService = new AnalyticsService();
        _serverService = new ServerService(_loggingService, _analyticsService);
        _clientService = new ClientService(_loggingService, _analyticsService);

        _statistics = new ServerStatistics();

        _serverService.RequestReceived += OnServerRequestReceived;
        _serverService.ErrorOccurred += OnServerError;
        _clientService.ResponseReceived += OnClientResponseReceived;
        _clientService.ErrorOccurred += OnClientError;

        StartServerCommand = new RelayCommand(_ => StartServer(), _ => !IsServerRunning);
        StopServerCommand = new RelayCommand(_ => StopServer(), _ => IsServerRunning);
        SendClientRequestCommand = new RelayCommand(_ => SendClientRequest(), _ => !string.IsNullOrEmpty(ClientUrl));
        ClearLogsCommand = new RelayCommand(_ => ClearLogs(), _ => true);
    }

    public int ServerPort
    {
        get => _serverPort;
        set { _serverPort = value; OnPropertyChanged(); }
    }

    public bool IsServerRunning
    {
        get => _isServerRunning;
        set { _isServerRunning = value; OnPropertyChanged(); }
    }

    public string ClientUrl
    {
        get => _clientUrl;
        set { _clientUrl = value; OnPropertyChanged(); }
    }

    public string ClientMethod
    {
        get => _clientMethod;
        set { _clientMethod = value; OnPropertyChanged(); }
    }

    public string ClientRequestBody
    {
        get => _clientRequestBody;
        set { _clientRequestBody = value; OnPropertyChanged(); }
    }

    public string ClientResponse
    {
        get => _clientResponse;
        set { _clientResponse = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public ServerStatistics Statistics
    {
        get => _statistics;
        set { _statistics = value; OnPropertyChanged(); }
    }

    public ObservableCollection<RequestLog> Logs => _loggingService.Logs;

    public List<string> Methods => _methods;

    public ICommand StartServerCommand { get; }
    public ICommand StopServerCommand { get; }
    public ICommand SendClientRequestCommand { get; }
    public ICommand ClearLogsCommand { get; }

    private void StartServer()
    {
        _serverService.Start(ServerPort);
        IsServerRunning = _serverService.IsRunning;
        StatusMessage = "Сервер запущен";
        RefreshStatistics();
    }

    private void StopServer()
    {
        _serverService.Stop();
        IsServerRunning = _serverService.IsRunning;
        StatusMessage = "Сервер остановлен";
    }

    private async void SendClientRequest()
    {
        try
        {
            StatusMessage = "Отправка запроса...";
            await _clientService.SendRequestAsync(ClientUrl, ClientMethod,
                ClientMethod == "POST" ? ClientRequestBody : null);
            RefreshStatistics();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    }

    private void ClearLogs()
    {
        _loggingService.ClearLogs();
        _analyticsService.Clear();
        _statistics = new ServerStatistics();
        OnPropertyChanged(nameof(Statistics));
    }

    private void OnServerRequestReceived(object? sender, RequestLog log)
    {
        RunOnUiThread(RefreshStatistics);
    }

    private void OnServerError(object? sender, string error)
    {
        RunOnUiThread(() => StatusMessage = error);
    }

    private void OnClientResponseReceived(object? sender, string response)
    {
        ClientResponse = response;
        StatusMessage = "Ответ получен";
    }

    private void OnClientError(object? sender, string error)
    {
        ClientResponse = error;
        StatusMessage = error;
    }

    private void RefreshStatistics()
    {
        Statistics = _analyticsService.GetStatistics();
    }

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;

        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(action);
            return;
        }

        action();
    }

    protected void OnPropertyChanged(string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
