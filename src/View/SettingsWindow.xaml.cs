using PilotLookUp.Model.Services;
using System;
using System.Linq;
using System.Windows;

namespace PilotLookUp.View
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            Owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            ShowServer.IsChecked = DisplaySettings.ShowServerName;
        }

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
