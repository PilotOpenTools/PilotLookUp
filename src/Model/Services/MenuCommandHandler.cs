using Ascon.Pilot.SDK.Menu;
using PilotLookUp.Interfaces;
using PilotLookUp.Objects;
using PilotLookUp.Update;
using System.Linq;
using PilotLookUp.View;

namespace PilotLookUp.Model.Services
{
    public class MenuCommandHandler : IMenuCommandHandler
    {
        private readonly IViewFactory _viewFactory;
        private readonly ISelectedService _selectedService;
        private readonly IClientEventService _clientEventService;

        /// <summary>Обновление модуля: пункт меню и окно. null - обновление не подключено (тесты).</summary>
        internal IUpdateUi Updates { get; set; }

        public MenuCommandHandler(
            IViewFactory viewFactory,
            ISelectedService selectedService,
            IClientEventService clientEventService)
        {
            _viewFactory = viewFactory;
            _selectedService = selectedService;
            _clientEventService = clientEventService;
        }

        public void BuildMainMenu(IMenuBuilder builder, string serverName)
        {
            var header = !DisplaySettings.ShowServerName || string.IsNullOrWhiteSpace(serverName) ? "PilotLookUp" : $"PilotLookUp · {serverName}";
            var item = builder.AddItem("PilotLookUp", 1).WithHeader(header);
            item.WithSubmenu().AddItem("LookSelected", 0).WithHeader("LookSelected");
            item.WithSubmenu().AddItem("LookDB", 1).WithHeader("LookDB");
            item.WithSubmenu().AddItem("Search", 2).WithHeader("Search");
            item.WithSubmenu().AddItem("EventMonitor", 3).WithHeader("EventMonitor");
            item.WithSubmenu().AddItem("PilotSettings", 4).WithHeader("Настройки…");
            if (Updates != null)
                item.WithSubmenu().AddItem("PilotUpdate", 5).WithHeader(Updates.MenuHeader);
        }

        public void BuildLookSelectedItem(IMenuBuilder builder)
        {
            builder.AddItem("LookSelected", 0).WithHeader("LookSelected");
        }

        public void ItemClick(string name)
        {
            _clientEventService.Raise(new MenuItemClickRecord(name));

            switch (name)
            {
                case "PilotSettings":
                    new SettingsWindow(Updates).ShowDialog();
                    return;
                case "PilotUpdate":
                    Updates?.ShowWindow();
                    return;
                case "LookDB":
                    _viewFactory.LookDB();
                    return;
                case "Search":
                    _viewFactory.SearchPage();
                    return;
                case "EventMonitor":
                    _viewFactory.EventMonitor();
                    return;
                case "LookSelected":
                    if (_selectedService.Selected?.Any() == true)
                        _viewFactory.LookSelection(_selectedService.Selected);
                    return;
            }
        }
    }
}
