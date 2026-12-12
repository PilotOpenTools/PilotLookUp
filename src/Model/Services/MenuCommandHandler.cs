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

        /// <summary>Обновление модуля для вкладки «Обновления» окна настроек. null - обновление не подключено (тесты).</summary>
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
            // Имя сервера пишется на головной кнопке «PilotOpenTools», а не на пункте PilotLookUp: подпись кладётся в общую ячейку,
            // корень выпадашки создаёт тот модуль, чей Build пришёл первым, и берёт её оттуда. Настройка «Показывать имя сервера» в «Настройках».
            OpenToolsMenu.SetRootSuffix(DisplaySettings.ShowServerName ? serverName : null);
            // Общая выпадашка «PilotOpenTools» в главном меню: PilotLookUp - группа внутри неё. null: меню строится повторно, группа уже есть.
            var group = OpenToolsMenu.AddGroup(builder, OpenToolsMenu.RankLookUp, "LookUp", "PilotLookUp", OpenToolsIcons.LookUp);
            if (group == null)
                return;
            OpenToolsMenu.Decorate(group.AddItem("LookSelected", 0).WithHeader("LookSelected"), OpenToolsIcons.LookSelected);
            OpenToolsMenu.Decorate(group.AddItem("LookDB", 1).WithHeader("LookDB"), OpenToolsIcons.LookDb);
            OpenToolsMenu.Decorate(group.AddItem("Search", 2).WithHeader("Search"), OpenToolsIcons.Search);
            OpenToolsMenu.Decorate(group.AddItem("EventMonitor", 3).WithHeader("EventMonitor"), OpenToolsIcons.Events);
            OpenToolsMenu.Decorate(group.AddItem("PilotSettings", 4).WithHeader("Настройки…"), OpenToolsIcons.Settings);
        }

        public void BuildLookSelectedItem(IMenuBuilder builder)
        {
            // Контекстное меню (правая кнопка): пункт в общем блоке PilotOpenTools после разделителя, значок тот же, что у команды «LookSelected» в выпадашке.
            OpenToolsMenu.AddContextItem(builder, OpenToolsMenu.RankLookUp, "LookSelected", "LookSelected", OpenToolsIcons.LookSelected);
        }

        /// <summary>Имя пункта «LookSelected» в контекстном меню (общий блок PilotOpenTools).</summary>
        private static readonly string ContextLookSelected = OpenToolsMenu.ContextItemName(OpenToolsMenu.RankLookUp, "LookSelected");

        public void ItemClick(string name)
        {
            if (name == ContextLookSelected)
                name = "LookSelected";
            _clientEventService.Raise(new MenuItemClickRecord(name));

            switch (name)
            {
                case "PilotSettings":
                    SettingsWindow.Open(Updates, SettingsTab.General);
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
