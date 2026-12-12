using PilotLookUp.Enums;
using PilotLookUp.Interfaces;
using PilotLookUp.Model;
using PilotLookUp.Objects;
using PilotLookUp.Update;
using PilotLookUp.ViewModel;
using PilotLookUp.View;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace PilotLookUp.UiPreview
{
    internal sealed class Scenario
    {
        public string Name;
        public Func<Window> Create;
        public Action<Window> Prepare;
        public int WaitMs = 1800;
        public bool CloseAfter = true;
    }

    /// <summary>Окна PilotLookUp, которые можно показать без клиента Pilot. Для сравнения «до» и «после» имена снимков не меняются.</summary>
    internal static class Scenarios
    {
        private const string Notes =
            "- Новое: обновление из релизов GitHub, пункт меню «Обновления…» и окно при выходе новой версии. " +
            "Модуль на сервере Pilot обновляет администратор или пользователь с правом на изменение объекта модуля; " +
            "если в базе уже новая версия, повторно она не загружается. В папке Development файлы заменяются на месте.\n" +
            "- Новое: просмотр действующих прав выбранного пользователя на объект, с наследованием и группами\n" +
            "- Новое: имя сервера в меню PilotLookUp, отображение настраивается";

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario { Name = "main-reference", Create = () => new MainView(null), CloseAfter = false, WaitMs = 2500 };
            // Боковая панель на странице, где кнопок «Задачи», «Атрибуты» и «Права» быть не должно: остальные идут подряд, без дыр
            yield return new Scenario { Name = "main-sidebar", Create = () => new MainView(new MainVM(new PreviewPages(), new ServerIdentity(null))), CloseAfter = false, WaitMs = 2500 };
            yield return new Scenario { Name = "settings", Create = () => Settings(Service(new Version(2, 8, 1, 0), Standalone(), null, "2.9.0.0"), SettingsTab.General) };
            yield return new Scenario { Name = "updates-available", Create = () => Settings(Service(new Version(2, 8, 1, 0), Standalone(), null, "2.9.0.0"), SettingsTab.Updates), WaitMs = 3000 };
            yield return new Scenario { Name = "updates-current", Create = () => Settings(Service(new Version(2, 9, 0, 0), Standalone(), null, "2.9.0.0"), SettingsTab.Updates), WaitMs = 3000 };
            yield return new Scenario { Name = "updates-no-rights", Create = () => Settings(Service(new Version(2, 8, 1, 0), Server(), new PreviewServer(false), "2.9.0.0"), SettingsTab.Updates), WaitMs = 3000 };
            yield return new Scenario { Name = "updates-error", Create = () => Settings(Service(new Version(2, 8, 1, 0), Standalone(), null, "2.9.0.0", fail: true), SettingsTab.Updates), WaitMs = 3000 };
            yield return new Scenario { Name = "user-access", Create = UserAccess, Prepare = w => ((UserAccessWindow)w).People.SelectedIndex = 1, WaitMs = 2000 };
        }

        private static Window Settings(UpdateService service, SettingsTab tab)
        {
            var window = new SettingsWindow(new PreviewUi(service));
            window.Select(tab);
            return window;
        }

        private static InstallInfo Standalone()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ASCON", "Pilot-ICE Enterprise", "Development", "PilotLookUp");
            Directory.CreateDirectory(dir);
            return new InstallInfo { Kind = InstallKind.Standalone, Directory = dir };
        }

        private static InstallInfo Server() => new InstallInfo
        {
            Kind = InstallKind.Server,
            FileId = Guid.NewGuid(),
            Directory = @"C:\Users\user\AppData\Local\ASCON\Pilot-ICE Enterprise\Databases\demo\26.20\Plugins\0a1b2c3d",
        };

        private static UpdateService Service(Version running, InstallInfo install, IServerModules server, string latest, bool fail = false)
        {
            var zip = new byte[] { 1, 2, 3 };
            var json = ReleaseJson(latest, zip);
            var http = new HttpClient(new PreviewHandler(json, fail ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK));
            var work = Path.Combine(Path.GetTempPath(), "plu-preview-work-" + Guid.NewGuid().ToString("N"));
            var cache = Path.Combine(Path.GetTempPath(), "plu-preview-cache-" + Guid.NewGuid().ToString("N") + ".xml");
            var env = new UpdateEnvironment { Running = running, Install = install, WorkRoot = work };
            return new UpdateService(env, new GitHubReleaseClient(http, cache, UpdateEnvironment.Repo, UpdateEnvironment.AssetName),
                new PackageDownloader(http), server, new StandaloneInstaller(install.Directory ?? work, work), new PreviewStore(), new PreviewLog());
        }

        private static Window UserAccess() => new UserAccessWindow("Проект «Склад-2»", Guid.NewGuid(),
            () => new[]
            {
                new AccessPerson(1, "Алексеева Марина", "alekseeva"),
                new AccessPerson(2, "Иванов Иван", "ivanov"),
                new AccessPerson(3, "Козлов Пётр", "kozlov"),
                new AccessPerson(4, "Петрова Анна", "petrova"),
            },
            id => Task.FromResult("Итог: чтение и изменение.\n\nПрямые права: нет.\nУнаследовано от «Проекты»: чтение.\nГруппа «Проектировщики»: изменение.\nАдминистратор базы: нет."));

        private static string ReleaseJson(string tag, byte[] zip) =>
            "{\"tag_name\":\"" + tag + "\",\"html_url\":\"https://github.com/PilotOpenTools/PilotLookUp/releases/tag/" + tag + "\"," +
            "\"draft\":false,\"prerelease\":false,\"published_at\":\"2026-12-12T15:01:16Z\",\"body\":" + Quote(Notes) + "," +
            "\"assets\":[{\"name\":\"PilotLookUp.zip\",\"state\":\"uploaded\",\"size\":" + zip.Length + ",\"digest\":\"sha256:" + FileUtil.Sha256Hex(zip) + "\"," +
            "\"browser_download_url\":\"https://github.com/PilotOpenTools/PilotLookUp/releases/download/" + tag + "/PilotLookUp.zip\"}]}";

        private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
    }

    internal sealed class PreviewPage : IPage
    {
        public PagesName GetName() => PagesName.EventMonitor;
    }

    internal sealed class PreviewPages : IPageService
    {
        public IPage ActivePage { get; } = new PreviewPage();
        public event Action<IPage> PageChanged { add { } remove { } }
        public void GoToPage(PagesName pageName) { }
        public void CreatePage(PagesName pageName, ObjectSet dataObj = null) { }
    }

    internal sealed class PreviewUi : IUpdateUi
    {
        public PreviewUi(UpdateService service) => Service = service;
        public UpdateService Service { get; }
        public void ShowWindow() { }
    }

    internal sealed class PreviewHandler : HttpMessageHandler
    {
        private readonly string _json;
        private readonly HttpStatusCode _code;

        public PreviewHandler(string json, HttpStatusCode code = HttpStatusCode.OK)
        {
            _json = json;
            _code = code;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_code) { Content = new StringContent(_json, Encoding.UTF8, "application/json"), RequestMessage = request };
            return Task.FromResult(response);
        }
    }

    internal sealed class PreviewStore : IUpdateStore
    {
        public bool AutoCheck { get; set; } = true;
        public Version SkippedVersion { get; set; }
        public Version NotifiedVersion { get; set; }
        public DateTime? NextAutoCheckUtc { get; set; }
        public int Failures { get; set; }
    }

    internal sealed class PreviewLog : IUpdateLog
    {
        public void Info(string message) { }
        public void Warn(string message, Exception exception = null) { }
    }

    internal sealed class PreviewServer : IServerModules
    {
        private readonly bool _canEdit;
        public PreviewServer(bool canEdit) => _canEdit = canEdit;

        public string CurrentPersonName => "Иванов Иван";

        public Task<ServerLookup> FindAsync(Guid runningFileId, CancellationToken ct) => Task.FromResult(new ServerLookup
        {
            Module = new ServerModule
            {
                ObjectId = Guid.NewGuid(),
                Name = "PilotLookUp",
                Additional = "Версия 2.8.1 - Размер 3,3 МБ",
                DbVersion = new Version(2, 8, 1, 0),
                CurrentFileId = runningFileId,
                CanEdit = _canEdit,
                CannotEditWhy = _canEdit ? null : "у вас такого права нет",
            },
        });

        public Task<ServerModule> UploadAsync(ServerModule current, PackageInfo package, string reason, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
