using Ascon.Pilot.SDK;
using PilotLookUp.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PilotLookUp.Model.Services
{
    internal static class AccessExplanation
    {
        public static async Task<string> DescribeAsync(IObjectsRepository repository, IDataObject selected, int personId)
        {
            var id = selected.Id;
            var effective = repository.GetCurrentAccess(id, personId);
            var result = FormatAccess(effective, Environment.NewLine);
            try
            {
                var person = repository.GetPerson(personId);
                if (person.IsAdmin)
                    return result + "\n\nОснование — администратор базы Pilot.";

                var current = repository.GetCachedObject(id);
                if (current?.State != DataState.Loaded) current = selected;
                var state = current.ObjectStateInfo?.State;
                if (state == ObjectState.InRecycleBin || state == ObjectState.DeletedPermanently)
                    return result + "\n\nДоступ определён правилами Pilot для удалённого объекта.";
                if (state == ObjectState.Frozen)
                    result += "\n\nОбъект заморожен. Pilot ограничивает действующие права.";

                var units = new HashSet<int>(person.AllOrgUnits());
                var now = DateTime.UtcNow;
                var typeId = current.Type.Id;
                var records = current.Access2.Where(r => units.Contains(r.OrgUnitId)
                    && r.Access.ValidThrough >= now
                    && (r.Access.TypeIds == null || r.Access.TypeIds.Length == 0 || r.Access.TypeIds.Contains(typeId)))
                    .OrderBy(r => r.Access.IsInherited).ThenBy(r => r.OrgUnitId).ToArray();
                if (records.Length == 0)
                    return result + "\n\nВ доступных записях объекта нет действующих назначений для пользователя.";

                var sources = records.Where(r => r.Access.IsInherited && r.InheritanceSource != Guid.Empty)
                    .Select(r => r.InheritanceSource).Distinct();
                var names = (await Task.WhenAll(sources.Select(async source =>
                    (Id: source, Name: await SourceNameAsync(repository, source))))).ToDictionary(x => x.Id, x => x.Name);

                var recipients = records.Select(r => r.OrgUnitId).Distinct()
                    .ToDictionary(unitId => unitId, unitId => UnitName(repository, unitId));
                var rows = records.Select(r =>
                {
                    var location = "На этом объекте";
                    if (r.Access.IsInherited)
                        location = r.InheritanceSource == Guid.Empty ? "Унаследовано (источник не указан)"
                            : "Унаследовано от " + names[r.InheritanceSource];
                    var kind = r.Access.Type == AccessType.Deny ? "Запрет" : "Разрешение";
                    return $"{location}\n{recipients[r.OrgUnitId]} · {kind}: {FormatAccess(r.Access.AccessLevel, ", ")}";
                });
                return result + "\n\nНазначения прав\n\n" + string.Join("\n\n", rows);
            }
            catch (Exception ex)
            {
                return result + "\n\nНе удалось прочитать основания доступа. " + ex.Message;
            }
        }

        private static string UnitName(IObjectsRepository repository, int id)
        {
            var unit = repository.GetOrganisationUnit(id);
            if (unit == null) return $"Оргединица #{id}";
            var kind = unit.Kind() switch
            {
                OrganizationUnitKind.Group => "Группа",
                OrganizationUnitKind.Position => "Должность",
                _ => "Подразделение"
            };
            return $"{kind} «{unit.Title}» (#{id})";
        }

        private static async Task<string> SourceNameAsync(IObjectsRepository repository, Guid id)
        {
            try
            {
                var source = repository.GetCachedObject(id);
                if (source?.State != DataState.Loaded)
                    source = await repository.GetObjectWithTimeout(id);
                if (!string.IsNullOrWhiteSpace(source?.DisplayName))
                    return $"«{source.DisplayName}» ({id})";
            }
            catch (Exception)
            {
                // Имя недоступного предка необязательно: GUID источника указан в самой записи.
            }
            return id.ToString();
        }

        private static string FormatAccess(AccessLevel access, string separator)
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
            return string.Join(separator, labels);
        }
    }
}
