using Ascon.Pilot.SDK;
using PilotLookUp.View;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace PilotLookUp.Update
{
    /// <summary>Что нужно меню и окну настроек от обновления.</summary>
    internal interface IUpdateUi
    {
        /// <summary>Заголовок пункта меню: «Обновления…» или «Обновление: вышла 2.9.0…».</summary>
        string MenuHeader { get; }

        void ShowWindow();
    }

    /// <summary>
    /// Собирает обновление из того, что даёт клиент (хранилище объектов, изменение объектов, связь) и запускает фоновую
    /// проверку. Ошибка при сборке не должна мешать загрузке модуля: тогда обновление просто выключено.
    /// </summary>
    internal sealed class UpdateManager : IUpdateUi
    {
        /// <summary>Переменная окружения (в том числе на уровне ПК: <c>setx /M</c>): off/0/false/no выключает обновление совсем.</summary>
        public const string PolicyVariable = "PILOTLOOKUP_UPDATE";

        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(45);

        private readonly UpdateService _service;
        private readonly IUpdateLog _log;
        private readonly object _sync = new object();
        private UpdateWindow _window;
        private bool _started;

        private UpdateManager(UpdateService service, IUpdateLog log)
        {
            _service = service;
            _log = log;
        }

        public UpdateService Service => _service;

        public string MenuHeader
        {
            get
            {
                var status = _service.Status;
                if (status.CanInstall && status.Latest != null)
                    return $"Обновление: вышла {ModuleVersion.Display(status.Latest.Version)}…";
                return status.State == UpdateState.RestartRequired ? "Обновление: перезапустите Pilot…" : "Обновления…";
            }
        }

        public static UpdateManager Create(IObjectsRepository repository, IObjectModifier modifier, IPilotServiceProvider services)
        {
            try
            {
                var assembly = typeof(UpdateManager).Assembly;
                var data = DataDirectory;
                var log = new FileUpdateLog(Path.Combine(data, "update.log"));
                var store = new FileUpdateStore(Path.Combine(data, "update.xml"), log);

                var debug = assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled == true;
                var install = InstallLocator.Classify(assembly.Location, debug, IsReparsePoint);
                var running = ModuleVersion.Normalize(assembly.GetName().Version);
                var env = new UpdateEnvironment
                {
                    Running = running,
                    Install = install,
                    WorkRoot = Path.Combine(data, "update"),
                    DisabledReason = PolicyReason(),
                };

                var http = CreateHttpClient(running);
                var releases = new GitHubReleaseClient(http, Path.Combine(data, "latest-release.xml"), UpdateEnvironment.Repo, UpdateEnvironment.AssetName);
                var server = install.Kind == InstallKind.Server && modifier != null
                    ? new PilotServerModules(repository, modifier, ConnectionProbe(services), log)
                    : null;
                var standalone = install.Kind == InstallKind.Standalone
                    ? new StandaloneInstaller(install.Directory, env.WorkRoot)
                    : null;

                var service = new UpdateService(env, releases, new PackageDownloader(http), server, standalone, store, log);
                log.Info($"PilotLookUp {ModuleVersion.Display(running)}: способ установки {install.Kind}" +
                         (install.Kind == InstallKind.Server ? $", файл {install.FileId}" : "") + (env.DisabledReason != null ? ", обновление выключено политикой" : "") + ".");
                return new UpdateManager(service, log);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                return CreateDisabled("обновление не запущено из-за ошибки инициализации: " + ex.Message);
            }
        }

        /// <summary>Обновление выключено: статус «выключено», ни сети, ни записи.</summary>
        public static UpdateManager CreateDisabled(string reason)
        {
            var env = new UpdateEnvironment
            {
                Running = ModuleVersion.Normalize(typeof(UpdateManager).Assembly.GetName().Version),
                Install = new InstallInfo { Kind = InstallKind.Unknown },
                DisabledReason = reason,
            };
            var log = new FileUpdateLog(Path.Combine(DataDirectory, "update.log"));
            return new UpdateManager(new UpdateService(env, null, null, null, null, new FileUpdateStore(null, log), log), log);
        }

        /// <summary>Фоновая проверка через 45 секунд после старта: Pilot успевает загрузиться, а сеть не тормозит запуск.</summary>
        public void Start()
        {
            lock (_sync)
            {
                if (_started)
                    return;
                _started = true;
            }

            Task.Run(async () =>
            {
                try
                {
                    var folder = DirectoryOfStandalone();
                    if (folder != null)
                        StandaloneInstaller.CleanUp(folder);

                    await Task.Delay(StartupDelay).ConfigureAwait(false);
                    var status = await _service.CheckAsync(false).ConfigureAwait(false);
                    if (status.State == UpdateState.Available && status.Latest != null &&
                        (_service.Settings.NotifiedVersion == null || ModuleVersion.Compare(_service.Settings.NotifiedVersion, status.Latest.Version) != 0))
                    {
                        _service.Settings.NotifiedVersion = status.Latest.Version;
                        Application.Current?.Dispatcher.BeginInvoke(new Action(ShowWindow));
                    }
                }
                catch (Exception ex)
                {
                    _log.Warn("Фоновая проверка обновлений не выполнена", ex);
                }
            });
        }

        public void ShowWindow()
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(ShowWindow));
                return;
            }

            if (_window != null && _window.IsLoaded)
            {
                _window.Activate();
                return;
            }

            _window = new UpdateWindow(_service);
            _window.Closed += (s, e) => _window = null;
            _window.Show();
        }

        private string DirectoryOfStandalone()
        {
            var assembly = typeof(UpdateManager).Assembly;
            var debug = assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled == true;
            var install = InstallLocator.Classify(assembly.Location, debug, IsReparsePoint);
            return install.Kind == InstallKind.Standalone ? install.Directory : null;
        }

        public static string DataDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PilotLookUp");

        private static string PolicyReason()
        {
            var value = Environment.GetEnvironmentVariable(PolicyVariable);
            return !string.IsNullOrWhiteSpace(value) && new[] { "off", "0", "false", "no", "disable", "disabled" }
                .Contains(value.Trim().ToLowerInvariant())
                ? $"Обновление выключено переменной окружения {PolicyVariable}={value.Trim()}."
                : null;
        }

        private static bool IsReparsePoint(string path)
        {
            try
            {
                var info = new DirectoryInfo(path);
                return info.Exists && (info.Attributes & FileAttributes.ReparsePoint) != 0;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>true/false - состояние связи с сервером; null - клиент не даёт узнать (тогда считаем, что связь есть).</summary>
        private static Func<bool?> ConnectionProbe(IPilotServiceProvider services)
        {
            IConnectionStateProvider provider = null;
            try
            {
                provider = services?.GetServices<IConnectionStateProvider>().FirstOrDefault();
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                // сервис не предоставлен этой версией клиента
            }

            return provider == null ? (Func<bool?>)(() => null) : () =>
            {
                try { return provider.IsOnline(); }
                catch (Exception ex) when (!(ex is OutOfMemoryException)) { return null; }
            };
        }

        private static HttpClient CreateHttpClient(Version running)
        {
            // GitHub принимает только TLS 1.2+: если процесс не на системных настройках, добавляем его (только добавляем)
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault)
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

            // прокси из настроек Windows, с учётными данными пользователя (корпоративные прокси с проверкой подлинности)
            var proxy = WebRequest.GetSystemWebProxy();
            proxy.Credentials = CredentialCache.DefaultCredentials;
            var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = true, Proxy = proxy };
            var http = new HttpClient(new RedirectGuardHandler(handler)) { Timeout = TimeSpan.FromMinutes(5) };
            // только имя клиента и версия: ни имени пользователя, ни базы, ни сервера в запросах к GitHub нет
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PilotLookUp-Updater/" + running);
            return http;
        }
    }
}
