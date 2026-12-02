using Ascon.Pilot.SDK;
using PilotLookUp.Contracts;
using PilotLookUp.Model.Services;
using System.Linq;
using System.Windows;
using PilotLookUp.Enums;
using PilotLookUp.Interfaces;
using PilotLookUp.Objects;
using PilotLookUp.View;

namespace PilotLookUp.Model.Factories
{
    public class ViewFactory : IViewFactory
    {
        private readonly IViewModelFactory _viewModelFactory;

        private readonly IObjectsRepository _repository;

        public ViewFactory(IViewModelFactory viewModelFactory, IObjectsRepository repository)
        {
            _viewModelFactory = viewModelFactory;
            _repository = repository;
        }

        public void LookSelection(ObjectSet selected)
        {
            if (!selected.IsLookable) return;
            var startInfo = new StartViewInfo { PageName = PagesName.LookUpPage, SelectedObject = selected };
            Show(startInfo);
        }

        public void ShowUserAccess(Ascon.Pilot.SDK.IDataObject selected)
        {
            var id = selected.Id;
            var window = new UserAccessWindow(selected.DisplayName, id,
                () => _repository.GetPeople().Where(p => !p.IsDeleted)
                    .Select(p => new AccessPerson(p.Id, p.DisplayName, p.Login)).ToArray(),
                personId => AccessExplanation.DescribeAsync(_repository, selected, personId));
            window.Owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            window.ShowDialog();
        }

        public void LookDB() 
        {
            var startInfo = new StartViewInfo { PageName = PagesName.DBPage };
            Show(startInfo);
        }

        public void SearchPage()
        {
            var startInfo = new StartViewInfo { PageName = PagesName.SearchPage };
            Show(startInfo);
        }

        public void EventMonitor()
        {
            var startInfo = new StartViewInfo { PageName = PagesName.EventMonitor };
            Show(startInfo);
        }

        private void Show(StartViewInfo info)
        {
            var viewModel = _viewModelFactory.CreateMainVM(info);
            var window = new MainView(viewModel);
            window.Show();
        }
    }
}
