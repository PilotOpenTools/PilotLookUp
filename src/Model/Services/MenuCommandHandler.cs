using Ascon.Pilot.SDK.Menu;
using PilotLookUp.Interfaces;
using PilotLookUp.Objects;
using PilotLookUp.Update;
using System.Linq;
using PilotLookUp.View;
using PilotOpenTools.Menu;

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
            // Общая выпадашка «PilotOpenTools» в главном меню: PilotLookUp - группа внутри неё. null: меню строится повторно, группа уже есть.
            var group = OpenToolsMenu.AddGroup(builder, OpenToolsMenu.RankLookUp, "LookUp", header, OpenToolsIcons.LookUp);
            if (group == null)
                return;
            OpenToolsMenu.Decorate(group.AddItem("LookSelected", 0).WithHeader("LookSelected"), OpenToolsIcons.LookSelected);
            OpenToolsMenu.Decorate(group.AddItem("LookDB", 1).WithHeader("LookDB"), OpenToolsIcons.LookDb);
            OpenToolsMenu.Decorate(group.AddItem("Search", 2).WithHeader("Search"), OpenToolsIcons.Search);
            OpenToolsMenu.Decorate(group.AddItem("EventMonitor", 3).WithHeader("EventMonitor"), OpenToolsIcons.Events);
            OpenToolsMenu.Decorate(group.AddItem("PilotSettings", 4).WithHeader("Настройки…"), OpenToolsIcons.Settings);
            if (Updates != null)
                group.AddItem("PilotUpdate", 5).WithHeader(Updates.MenuHeader);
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
