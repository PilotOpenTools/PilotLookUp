using PilotLookUp.Update;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PilotLookUp.View
{
    /// <summary>
    /// Вкладка «Обновления» окна настроек: что установлено, что вышло, что можно сделать и почему нельзя.
    /// Устанавливает только по кнопке. Проверка идёт, когда вкладку впервые открыли.
    /// </summary>
    public partial class UpdatesPage : UserControl
    {
        private const int MaxNotes = 6000;

        private UpdateService _service;
        private CancellationTokenSource _cts;
        private bool _busy;

        public UpdatesPage()
        {
            InitializeComponent();
            Loaded += async (s, e) =>
            {
                if (_service == null)
                    return;
                _service.StatusChanged -= OnStatusChanged;
                _service.StatusChanged += OnStatusChanged;
                Render(_service.Status);
                if (_service.Status.State == UpdateState.NotChecked && !_busy)
                    await RunCheckAsync();
            };
            Unloaded += (s, e) =>
            {
                if (_service != null)
                    _service.StatusChanged -= OnStatusChanged;
            };
        }

        internal void Attach(UpdateService service)
        {
            _service = service;
            AutoCheck.IsChecked = service.Settings.AutoCheck;
            Render(service.Status);
        }

        /// <summary>Окно закрывается: отменить загрузку и перестать слушать службу.</summary>
        internal void Detach()
        {
            if (_service != null)
                _service.StatusChanged -= OnStatusChanged;
            _cts?.Cancel();
        }

        /// <summary>Посреди установки окно не закрывается: файл уже скачан или пишется на сервер.</summary>
        internal bool IsInstalling => _busy && _service?.Status.State == UpdateState.Installing;

        private void OnStatusChanged(UpdateStatus status) =>
            Dispatcher.BeginInvoke(new Action(() => Render(status)));

        private void Render(UpdateStatus status)
        {
            Header.Text = "PilotLookUp " + ModuleVersion.Display(status.Running ?? _service.Running);
            Where.Text = Describe(_service.Install);
            StatusText.Text = status.Message ?? "";
            if (status.State == UpdateState.InstallFailed || status.State == UpdateState.CheckFailed)
                StatusText.SetResourceReference(TextBlock.ForegroundProperty, "InfoPanelErrorLineBrush");
            else
                StatusText.ClearValue(TextBlock.ForegroundProperty); // цвет текста по теме Pilot (светлая и тёмная)

            var notes = status.Latest?.Notes;
            NotesBox.Visibility = string.IsNullOrWhiteSpace(notes) ? Visibility.Collapsed : Visibility.Visible;
            if (!string.IsNullOrWhiteSpace(notes))
            {
                NotesHeader.Text = "Что нового в " + status.Latest.Tag;
                Notes.Text = notes.Length > MaxNotes ? notes.Substring(0, MaxNotes) + "…" : notes;
            }

            InstallButton.IsEnabled = status.CanInstall && !_busy;
            SkipButton.IsEnabled = status.State == UpdateState.Available && !_busy;
            CheckButton.IsEnabled = !_busy && status.State != UpdateState.Installing;
            ReleaseButton.IsEnabled = status.Latest != null && Uri.IsWellFormedUriString(status.Latest.PageUrl, UriKind.Absolute);
        }

        private static string Describe(InstallInfo install)
        {
            switch (install?.Kind)
            {
                case InstallKind.Server:
                    return "Установлен как модуль на сервере Pilot: клиент скачивает его при запуске. Обновление загружается на сервер и действует для всех, кому модуль назначен.";
                case InstallKind.Standalone:
                    return "Установлен в папке пользователя: " + install.Directory;
                case InstallKind.Link:
                    return "Папка модуля - ссылка (PilotLauncher): " + install.Directory;
                case InstallKind.DebugBuild:
                    return "Отладочная сборка: " + install.Directory;
                default:
                    return install?.Directory != null ? "Путь модуля: " + install.Directory : "";
            }
        }

        private void SetBusy(bool busy, string step = null)
        {
            _busy = busy;
            ProgressPanel.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            Step.Text = step ?? "";
            Bar.IsIndeterminate = busy;
            Bar.Value = 0;
            Render(_service.Status);
        }

        private async Task RunCheckAsync()
        {
            SetBusy(true, "Проверяю обновления…");
            try
            {
                await _service.CheckAsync(true);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                StatusText.Text = "Проверка не удалась: " + ex.Message;
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void CheckClick(object sender, RoutedEventArgs e) => await RunCheckAsync();

        private async void SkipClick(object sender, RoutedEventArgs e)
        {
            SetBusy(true, "");
            try
            {
                await _service.SkipLatestAsync();
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message;
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void InstallClick(object sender, RoutedEventArgs e)
        {
            var status = _service.Status;
            if (!status.CanInstall || status.Latest == null)
                return;

            var version = ModuleVersion.Display(status.Latest.Version);
            var question = _service.Install.Kind == InstallKind.Server
                ? $"Загрузить PilotLookUp {version} на сервер Pilot?\n\nМодуль обновится у всех пользователей, которым он назначен: они получат его при следующем запуске Pilot. " +
                  "Прежняя версия останется в истории версий модуля."
                : $"Установить PilotLookUp {version} в папку модуля?\n\n{_service.Install.Directory}\n\nНовая версия включится после перезапуска Pilot.";
            if (MessageBox.Show(Window.GetWindow(this), question, "PilotLookUp", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            _cts = new CancellationTokenSource();
            SetBusy(true, "Начинаю…");
            var step = new Progress<string>(text => Step.Text = text);
            var download = new Progress<double>(value =>
            {
                Bar.IsIndeterminate = false;
                Bar.Value = value;
            });
            try
            {
                await _service.InstallAsync(step, download, _cts.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                StatusText.Text = "Не удалось обновить: " + ex.Message;
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetBusy(false);
            }
        }

        private void AutoCheckClick(object sender, RoutedEventArgs e) =>
            _service.Settings.AutoCheck = AutoCheck.IsChecked == true;

        private void ReleaseClick(object sender, RoutedEventArgs e)
        {
            var url = _service.Status.Latest?.PageUrl;
            if (url == null || !url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                StatusText.Text = "Не удалось открыть страницу релиза: " + ex.Message;
            }
        }
    }
}
