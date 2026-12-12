using Ascon.Pilot.SDK;

namespace PilotLookUp.Model
{
    public sealed class ServerIdentity
    {
        private readonly IClientInfo _clientInfo;
        public ServerIdentity(IClientInfo clientInfo) => _clientInfo = clientInfo;

        public string Name
        {
            get
            {
                var uri = _clientInfo?.ConnectionString;
                return uri != null && uri.IsAbsoluteUri && !string.IsNullOrWhiteSpace(uri.Host)
                    ? uri.Host : "не определён";
            }
        }
    }
}
