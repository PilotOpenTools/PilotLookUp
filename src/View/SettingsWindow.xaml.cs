using PilotLookUp.Model.Services;
using PilotLookUp.Update;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace PilotLookUp.View
{
    internal enum SettingsTab
    {
        General,
        Updates,
    }

    /// <summary>
    /// Настройки PilotLookUp во вкладках. Окно одно на клиент и открывается без блокировки Pilot: так его может открыть сама проверка
    /// обновлений, когда вышла новая версия. Настройки применяются сразу, поэтому кнопки «Сохранить» нет.
    /// </summary>
    public partial class SettingsWindow
    {
        private static SettingsWindow _current;

        public SettingsWindow() : this(null)
        {
        }

        internal SettingsWindow(IUpdateUi updates)
        {
            InitializeComponent();
            Owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            ShowServer.IsChecked = DisplaySettings.ShowServerName;

            if (updates?.Service == null)
                UpdatesTab.Visibility = Visibility.Collapsed;
            else
                UpdatesPage.Attach(updates.Service);

            // посреди установки окно не закрывается: файл уже скачан или пишется на сервер
            Closing += (s, e) => e.Cancel = UpdatesPage.IsInstalling;
            Closed += (s, e) => UpdatesPage.Detach();
        }

        /// <summary>Показывает окно настроек на нужной вкладке; если оно уже открыто, переключает его.</summary>
        internal static void Open(IUpdateUi updates, SettingsTab tab)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(() => Open(updates, tab)));
                return;
            }

            if (_current != null)
            {
                _current.Select(tab);
                _current.Activate();
                return;
            }

            var window = new SettingsWindow(updates);
            _current = window;
            window.Closed += (s, e) => _current = null;
            window.Select(tab);
            window.Show();
        }

        internal void Select(SettingsTab tab) =>
            Tabs.SelectedItem = tab == SettingsTab.Updates && UpdatesTab.Visibility == Visibility.Visible ? (object)UpdatesTab : GeneralTab;

        // IsCancel работает только у окна, открытого через ShowDialog; это окно открывается через Show, поэтому закрываем сами.
        // Посреди установки Closing отменяет закрытие.
        private void CloseClick(object sender, RoutedEventArgs e) => Close();

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && !e.Handled)
            {
                e.Handled = true;
                Close();
            }
        }

        private void ShowServerClick(object sender, RoutedEventArgs e)
        {
            try
            {
                DisplaySettings.Save(ShowServer.IsChecked == true);
                SaveError.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                SaveError.Text = "Не удалось сохранить настройку: " + ex.Message;
                SaveError.Visibility = Visibility.Visible;
            }
        }
    }
}
