using PilotLookUp.Model.Services;
using PilotLookUp.Update;
using System;
using System.Linq;
using System.Windows;

namespace PilotLookUp.View
{
    public partial class SettingsWindow : Window
    {
        private readonly IUpdateUi _updates;

        public SettingsWindow() : this(null)
        {
        }

        internal SettingsWindow(IUpdateUi updates)
        {
            InitializeComponent();
            _updates = updates;
            UpdatesButton.Visibility = updates == null ? Visibility.Collapsed : Visibility.Visible;
            Owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            ShowServer.IsChecked = DisplaySettings.ShowServerName;
        }

        private void UpdatesClick(object sender, RoutedEventArgs e) => _updates?.ShowWindow();

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            try
            {
                DisplaySettings.Save(ShowServer.IsChecked == true);
                MessageBox.Show("Настройка сохранена. Изменение названия меню появится при следующем построении меню Pilot. Если название не обновилось, перезапустите клиент.",
                    "PilotLookUp", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить настройку. " + ex.Message,
                    "PilotLookUp", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
