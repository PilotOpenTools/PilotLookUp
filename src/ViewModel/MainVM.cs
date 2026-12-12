using PilotLookUp.Commands;
using PilotLookUp.Enums;
using PilotLookUp.Interfaces;
using PilotLookUp.Model;
using PilotLookUp.Objects.TypeHelpers;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace PilotLookUp.ViewModel
{
    public class MainVM : INotifyPropertyChanged, IDisposable
    {
        private IPageService _pageController { get; }

        public MainVM(IPageService pageService, ServerIdentity serverIdentity)
        {
            ServerName = "Сервер: " + serverIdentity.Name;
            _pageController = pageService;
            _pageController.PageChanged += page => SelectedControl = page;
            SelectedControl = _pageController.ActivePage;
        }

        public string ServerName { get; }

        private IPage _selectedControl;
        public IPage SelectedControl
        {
            get => _selectedControl;
            set
            {
                if (_selectedControl is INotifyPropertyChanged oldPage)
                    oldPage.PropertyChanged -= OnPagePropertyChanged;
                _selectedControl = value;
                if (_selectedControl is INotifyPropertyChanged newPage)
                    newPage.PropertyChanged += OnPagePropertyChanged;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TaskButtVisibilities));
                OnPropertyChanged(nameof(AttrButtVisibilities));
                OnPropertyChanged(nameof(UserAccessCommand));
                OnPropertyChanged(nameof(UserAccessButtonVisibility));
                OnPropertyChanged(nameof(ActivePage));
            }
        }

        // Кнопки боковой панели зависят от выбранного объекта страницы, а не только от самой страницы
        private void OnPagePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LookUpVM.DataObjectSelected))
                return;
            OnPropertyChanged(nameof(TaskButtVisibilities));
            OnPropertyChanged(nameof(AttrButtVisibilities));
            OnPropertyChanged(nameof(UserAccessButtonVisibility));
        }

        public PagesName ActivePage => _pageController.ActivePage.GetName();

        private bool _isTopmost;
        public bool IsTopmost
        {
            get => _isTopmost;
            set
            {
                _isTopmost = value;
                OnPropertyChanged();
            }
        }

        public Visibility TaskButtVisibilities
        {
            get
            {
                if (SelectedControl is LookUpVM lookUpVM
                        && lookUpVM.DataObjectSelected is ICustomTree customTree
                        && customTree.PilotObjectHelper is DataObjectHelper)
                    return Visibility.Visible;
                else if (SelectedControl is TaskTreeVM || SelectedControl is AttrVM)
                    return Visibility.Visible;
                // Collapsed, а не Hidden: скрытая кнопка занимает место в UniformGrid и оставляет дыру в колонке
                return Visibility.Collapsed;
            }
        }

        public Visibility AttrButtVisibilities => TaskButtVisibilities;

        public ICommand UserAccessCommand => (SelectedControl as LookUpVM)?.ShowUserAccessCommand;

        // Кнопка есть только когда ею можно воспользоваться: выбран объект базы, у которого есть права
        public Visibility UserAccessButtonVisibility => SelectedControl is LookUpVM { CanShowUserAccess: true }
            ? Visibility.Visible : Visibility.Collapsed;

        private ICommand _lookDBCommand;
        public ICommand LookDBCommand => _lookDBCommand ??= new RelayCommand<object>(_ => _pageController.CreatePage(PagesName.DBPage));

        private ICommand _searchCommand;
        public ICommand SearchCommand => _searchCommand ??= new RelayCommand<object>(_ => _pageController.GoToPage(PagesName.SearchPage));

        private ICommand _lookUpPageCommand;
        public ICommand LookUpPageCommand => _lookUpPageCommand ??= new RelayCommand<object>(_ => _pageController.GoToPage(PagesName.LookUpPage));

        private ICommand _taskTreeCommand;
        public ICommand TaskTreeCommand => _taskTreeCommand ??= new RelayCommand<object>(_ => _pageController.CreatePage(PagesName.TaskTree));

        private ICommand _attrCommand;
        public ICommand AttrCommand => _attrCommand ??= new RelayCommand<object>(_ => _pageController.CreatePage(PagesName.AttrPage));

        private ICommand _eventMonitorCommand;
        public ICommand EventMonitorCommand => _eventMonitorCommand ??= new RelayCommand<object>(_ => _pageController.GoToPage(PagesName.EventMonitor));

        public void Dispose()
        {
            if (_selectedControl is INotifyPropertyChanged page)
                page.PropertyChanged -= OnPagePropertyChanged;
            (_pageController as IDisposable)?.Dispose();
        }


        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
