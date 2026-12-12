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
        public static async Task<string> DescribeAsync(IObjectsRepository repository, Guid id, int personId)
        {
            var effective = repository.GetCurrentAccess(id, personId);
            var result = FormatAccess(effective, Environment.NewLine);
            try
            {
                var person = repository.GetPerson(personId);
                if (person.IsAdmin)
                    return result + "\n\nОснование — администратор базы Pilot.";

                var current = await repository.GetObjectWithTimeout(id);
                if (current == null || current.State != DataState.Loaded)
                    return result + "\n\nНе удалось загрузить актуальный объект. Основания доступа недоступны.";
                var state = current.ObjectStateInfo?.State;
                if (state == ObjectState.InRecycleBin || state == ObjectState.DeletedPermanently)
                    return result + "\n\nДоступ определён правилами Pilot для удалённого объекта.";
                if (state == ObjectState.Frozen)
                    result += "\n\nОбъект заморожен. Pilot ограничивает действующие права.";

                var units = new HashSet<int>(person.AllOrgUnits());
                var now = DateTime.UtcNow;
                var typeId = current.Type.Id;
                var records = new List<(IAccessRecord Record, Guid ObjectId, string ObjectName, bool Inherited)>();
                var visited = new HashSet<Guid>();
                var cursor = current;
                var blockedBySecret = false;
                string missing = null;
                while (cursor != null && visited.Add(cursor.Id))
                {
                    bool inherited = cursor.Id != id;
                    foreach (var record in cursor.Access2 ?? Enumerable.Empty<IAccessRecord>())
                    {
                        var access = record.Access;
                        if (!units.Contains(record.OrgUnitId) || access.ValidThrough < now ||
                            (access.TypeIds != null && access.TypeIds.Length > 0 && !access.TypeIds.Contains(typeId)))
                            continue;
                        if (inherited && (!access.IsInheritable ||
                            (blockedBySecret && access.Inheritance != AccessInheritance.InheritWholeSubtree)))
                            continue;
                        // Некоторые реализации возвращают уже унаследованные записи в Access2.
                        // Источник у них хранится в InheritanceSource.
                        var sourceId = record.Access.IsInherited && record.InheritanceSource != Guid.Empty
                            ? record.InheritanceSource : cursor.Id;
                        var sourceName = sourceId == cursor.Id ? cursor.DisplayName : null;
                        records.Add((record, sourceId, sourceName, sourceId != id));
                    }

                    blockedBySecret |= cursor.IsSecret;
                    var parentId = cursor.ParentId;
                    if (parentId == Guid.Empty || parentId == cursor.Id) break;
                    if (visited.Contains(parentId))
                    {
                        missing = "Обнаружен цикл в цепочке родителей.";
                        break;
                    }
                    IDataObject parent;
                    try
                    {
                        parent = await repository.GetObjectWithTimeout(parentId);
                    }
                    catch (Exception)
                    {
                        parent = null;
                    }
                    if (parent == null || parent.State != DataState.Loaded)
                    {
                        missing = $"Не удалось загрузить родительский объект {parentId}. Список оснований может быть неполным.";
                        break;
                    }
                    cursor = parent;
                }

                if (records.Count == 0)
                    return result + "\n\nВ доступных записях объекта нет действующих назначений для пользователя."
                        + (missing == null ? "" : "\n" + missing);

                records = records.GroupBy(entry => new
                {
                    entry.ObjectId, entry.Record.OrgUnitId, entry.Record.Access.Type,
                    entry.Record.Access.AccessLevel, entry.Record.Access.ValidThrough,
                    entry.Record.Access.Inheritance,
                    Types = string.Join(",", (entry.Record.Access.TypeIds ?? Array.Empty<int>()).OrderBy(x => x))
                }).Select(group => group.OrderByDescending(entry => entry.ObjectName != null).First()).ToList();

                var recipients = records.Select(r => r.Record.OrgUnitId).Distinct()
                    .ToDictionary(unitId => unitId, unitId => UnitName(repository, unitId));
                var rows = records.Select(entry =>
                {
                    var r = entry.Record;
                    var location = entry.Inherited
                        ? $"Унаследовано от «{entry.ObjectName ?? "имя недоступно"}» ({entry.ObjectId})"
                        : "На этом объекте";
                    var kind = r.Access.Type == AccessType.Deny ? "Запрет" : "Разрешение";
                    return $"{location}\n{recipients[r.OrgUnitId]} · {kind}: {FormatAccess(r.Access.AccessLevel, ", ")}";
                });
                if (missing != null) result += "\n\n" + missing;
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

        private static readonly (AccessLevel Flag, string Title)[] Actions = BuildActions();

        private static (AccessLevel Flag, string Title)[] BuildActions()
        {
            var actions = new List<(AccessLevel Flag, string Title)>
            {
                (AccessLevel.View, "Просмотр"), (AccessLevel.Create, "Создание")
            };
            // In SDKs with separate flags, Edit is their composite. Other SDKs expose one Edit flag.
            if (Enum.TryParse("EditAttributes", out AccessLevel editAttributes) &&
                Enum.TryParse("EditFiles", out AccessLevel editFiles) &&
                Enum.TryParse("Delete", out AccessLevel delete))
            {
                actions.Add((editAttributes, "Изменение атрибутов"));
                actions.Add((editFiles, "Изменение файлов"));
                actions.Add((delete, "Удаление"));
            }
            else if (Enum.TryParse("Edit", out AccessLevel edit))
                actions.Add((edit, "Изменение"));

            if (Enum.TryParse("Approve", out AccessLevel approve) || Enum.TryParse("Agreement", out approve))
                actions.Add((approve, "Согласование"));
            actions.Add((AccessLevel.Freeze, "Замораживание"));
            actions.Add((AccessLevel.Share, "Делегирование прав"));
            return actions.ToArray();
        }

        private static string FormatAccess(AccessLevel access, string separator)
        {
            if (access == AccessLevel.None) return "Нет прав на объект.";
            var labels = Actions.Where(a => access.HasFlag(a.Flag)).Select(a => a.Title);
            return string.Join(separator, labels);
        }
    }
}
