using Ascon.Pilot.SDK;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PilotLookUp.View
{
    internal sealed class AccessPerson
    {
        public AccessPerson(int id, string name, string login)
        {
            Id = id;
            Label = $"{name} ({login})";
        }

        public int Id { get; }
        public string Label { get; }
    }

    public partial class UserAccessWindow : Window
    {
        private readonly Func<AccessPerson[]> _loadPeople;
        private readonly Func<int, AccessLevel> _getAccess;
        private AccessPerson[] _people;
        private int _selectionVersion;
        private bool _closed;

        internal UserAccessWindow(string name, Guid id, Func<AccessPerson[]> loadPeople,
            Func<int, AccessLevel> getAccess)
        {
            InitializeComponent();
            ObjectName.Text = string.IsNullOrWhiteSpace(name) ? id.ToString() : name;
            ObjectName.ToolTip = id.ToString();
            _loadPeople = loadPeople;
            _getAccess = getAccess;
            Loaded += LoadDirectory;
            Closed += (_, __) => _closed = true;
        }

        private async void LoadDirectory(object sender, RoutedEventArgs e)
        {
            Loaded -= LoadDirectory;
            Query.Focus();
            Result.Text = "Загрузка оргструктуры…";
            try
            {
                var people = await Task.Run(() => _loadPeople().OrderBy(p => p.Label).ToArray());
                await Dispatcher.InvokeAsync(() =>
                {
                    if (_closed) return;
                    _people = people;
                    FilterPeople();
                });
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (!_closed) Result.Text = "Не удалось загрузить пользователей. " + ex.Message;
                });
            }
        }

        private void FilterChanged(object sender, TextChangedEventArgs e)
        {
            if (_people != null) FilterPeople();
        }

        private void FilterPeople()
        {
            var query = Query.Text.Trim();
            var matches = _people.Where(p => p.Label.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0).ToArray();
            People.SelectedItem = null;
            People.ItemsSource = matches;
            Result.Text = matches.Length == 0 ? "Пользователи не найдены." : "Выберите пользователя.";
        }

        private async void PersonChanged(object sender, SelectionChangedEventArgs e)
        {
            var version = ++_selectionVersion;
            if (!(People.SelectedItem is AccessPerson person)) return;
            Result.Text = "Проверка прав…";
            string description;
            try
            {
                var access = await Task.Run(() => _getAccess(person.Id));
                description = FormatAccess(access);
            }
            catch (Exception ex)
            {
                description = "Не удалось получить права. " + ex.Message;
            }
            await Dispatcher.InvokeAsync(() =>
            {
                if (!_closed && version == _selectionVersion)
                    Result.Text = person.Label + Environment.NewLine + Environment.NewLine + description;
            });
        }

        private static string FormatAccess(AccessLevel access)
        {
            if (access == AccessLevel.None) return "Нет прав на объект.";
            var actions = new (AccessLevel Flag, string Title)[]
            {
                (AccessLevel.View, "Просмотр"), (AccessLevel.Create, "Создание"),
                (AccessLevel.EditAttributes, "Изменение атрибутов"), (AccessLevel.EditFiles, "Изменение файлов"),
                (AccessLevel.Delete, "Удаление"), (AccessLevel.Agreement, "Согласование"),
                (AccessLevel.Freeze, "Замораживание"), (AccessLevel.Share, "Делегирование прав")
            };
            var labels = actions.Where(a => access.HasFlag(a.Flag)).Select(a => a.Title);
            return string.Join(Environment.NewLine, labels);
        }
    }
}
