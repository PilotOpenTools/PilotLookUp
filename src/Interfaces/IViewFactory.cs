using PilotLookUp.Objects;

namespace PilotLookUp.Interfaces
{
    public interface IViewFactory
    {
        void LookSelection(ObjectSet selected);
        void ShowUserAccess(Ascon.Pilot.SDK.IDataObject selected);
        void LookDB();
        void SearchPage();
        void EventMonitor();
    }
}
