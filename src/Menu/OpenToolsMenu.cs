// Меню PilotOpenTools: одна выпадающая кнопка «PilotOpenTools» в главном меню клиента Pilot для всех расширений организации.
// Протокол версии 1, описание: https://github.com/PilotOpenTools/.github/tree/main/open-tools-menu
//
// ЭТОТ ФАЙЛ КОПИРУЕТСЯ В МОДУЛИ БЕЗ ИЗМЕНЕНИЙ. Править его только в репозитории .github, а затем обновить копии.
// Модули независимы: ни один не ссылается на другой, общий у них только протокол (имена пунктов), поэтому меню
// собирается одинаково при любом порядке загрузки и когда установлен один модуль.
// Код рассчитан на C# 7.3 и .NET Framework 4.8.
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
#if !OPEN_TOOLS_NO_WPF
using System.Windows.Media;
#endif
using Ascon.Pilot.SDK.Menu;

namespace PilotOpenTools.Menu
{
    /// <summary>Выпадающая кнопка «PilotOpenTools» в главном меню клиента: найти или создать и положить в неё свой инструмент.</summary>
    internal static class OpenToolsMenu
    {
        /// <summary>Версия протокола. Меняется только при несовместимых изменениях имён пунктов.</summary>
        public const int ProtocolVersion = 1;

        /// <summary>Внутреннее имя корневого пункта в главном меню (одинаково у всех модулей).</summary>
        public const string RootName = "PilotOpenTools";

        /// <summary>Заголовок корневого пункта.</summary>
        public const string RootHeader = "PilotOpenTools";

        // Ранги: место инструмента в выпадашке. Порядок не зависит от порядка загрузки модулей.
        public const int RankChat = 10;
        public const int RankLookUp = 20;
        public const int RankReports = 30;
        public const int RankDynamo = 40;
        public const int RankTestHost = 50;
        /// <summary>Инструменты, которых нет в таблице: от 90 и выше, по алфавиту внутри ранга.</summary>
        public const int RankOther = 90;

        private const string ItemPrefix = "OpenTools_";

        /// <summary>
        /// Внутреннее имя пункта инструмента: <c>OpenTools_&lt;ранг из двух цифр&gt;_&lt;Id&gt;</c>. Только латиница, цифры и «_»
        /// (клиент делает из имени WPF-имя элемента). Имя содержит ранг, поэтому порядок пунктов считается по именам.
        /// </summary>
        public static string ItemName(int rank, string id)
        {
            if (rank < 0 || rank > 99)
                throw new ArgumentOutOfRangeException(nameof(rank), "Ранг от 0 до 99.");
            if (string.IsNullOrEmpty(id) || id.Any(c => !(c < 128 && (char.IsLetterOrDigit(c) || c == '_'))))
                throw new ArgumentException("Id инструмента: латиница, цифры и «_».", nameof(id));
            return ItemPrefix + rank.ToString("00", CultureInfo.InvariantCulture) + "_" + id;
        }

        /// <summary>
        /// Инструмент с одной командой: пункт прямо в выпадашке. Щелчок придёт в <c>OnMenuItemClick</c> с именем
        /// <see cref="ItemName"/>. Возвращает false, если пункт уже есть (меню строится повторно).
        /// Если выпадашку создать не удалось, пункт добавляется в главное меню отдельной кнопкой (как раньше): инструмент не пропадает.
        /// </summary>
        public static bool AddItem(IMenuBuilder mainMenu, int rank, string id, string header, OpenToolsIcon icon)
        {
            var name = ItemName(rank, id);
            var dropdown = TryGetDropdown(mainMenu);
            if (dropdown == null)
            {
                if (mainMenu.ItemNames.Contains(name))
                    return false;
                Decorate(mainMenu.AddItem(name, mainMenu.Count).WithHeader(header), icon);
                return true;
            }
            if (dropdown.ItemNames.Contains(name))
                return false;
            Decorate(dropdown.AddItem(name, IndexFor(dropdown, name)).WithHeader(header), icon);
            return true;
        }

        /// <summary>
        /// Инструмент с несколькими командами: пункт-группа с подменю. Возвращает подменю, в него модуль добавляет свои команды,
        /// или null, если группа уже есть (меню строится повторно, ничего добавлять не нужно).
        /// Если выпадашку создать не удалось, группа добавляется в главное меню отдельной кнопкой (как раньше).
        /// </summary>
        public static IMenuBuilder AddGroup(IMenuBuilder mainMenu, int rank, string id, string header, OpenToolsIcon icon)
        {
            var name = ItemName(rank, id);
            var dropdown = TryGetDropdown(mainMenu);
            if (dropdown == null)
            {
                if (mainMenu.ItemNames.Contains(name))
                    return null;
                return Decorate(mainMenu.AddItem(name, mainMenu.Count).WithHeader(header), icon).WithSubmenu();
            }
            if (dropdown.ItemNames.Contains(name))
                return null;
            return Decorate(dropdown.AddItem(name, IndexFor(dropdown, name)).WithHeader(header), icon).WithSubmenu();
        }

        /// <summary>Значок на пункт меню. Ошибка со значком не должна ломать меню: пункт остаётся без значка.</summary>
        public static IMenuItemBuilder Decorate(IMenuItemBuilder item, OpenToolsIcon icon)
        {
            if (icon == null)
                return item;
            try
            {
                return icon.ApplyTo(item);
            }
            catch (Exception)
            {
                return item;
            }
        }

        /// <summary>Подменю корневого пункта: создаёт пункт «PilotOpenTools» в главном меню, если его ещё нет. null, если не вышло.</summary>
        private static IMenuBuilder TryGetDropdown(IMenuBuilder mainMenu)
        {
            try
            {
                if (!mainMenu.ItemNames.Contains(RootName))
                    Decorate(mainMenu.AddItem(RootName, mainMenu.Count).WithHeader(RootHeader), OpenToolsIcons.Root).WithSubmenu();
                return mainMenu.GetItem(RootName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Индекс вставки: перед первым пунктом инструмента с большим именем (ранг, затем Id), иначе в конец.</summary>
        private static int IndexFor(IMenuBuilder dropdown, string name)
        {
            var index = 0;
            foreach (var existing in dropdown.ItemNames)
            {
                if (existing.StartsWith(ItemPrefix, StringComparison.Ordinal) && string.CompareOrdinal(existing, name) > 0)
                    return index;
                index++;
            }
            return dropdown.Count;
        }
    }

    /// <summary>Значок пункта меню: контур 24 на 24 одним цветом, цвет берётся у текущей темы клиента (светлая Jedi или тёмная Sith).</summary>
    internal sealed class OpenToolsIcon
    {
        /// <summary>Цвет, если тему определить не удалось: читается на светлом и на тёмном фоне меню (контраст не ниже 3:1).</summary>
        public const string FallbackGlyph = "#8C8C8C";

        /// <summary>Цвет значка на синей полосе главного меню (верхний уровень): светлый в обеих темах клиента.</summary>
        public const string OnBarColor = "#F0F0F0";

        private readonly string _path;
        private readonly string _color;

        /// <param name="pathData">Данные контура в синтаксисе пути SVG (M, L, H, V, C, A, Z; координаты 0..24; числа и флаги через пробел).</param>
        /// <param name="color">Постоянный цвет (#RRGGBB). Без него цвет берётся у темы клиента при каждой сборке меню.</param>
        public OpenToolsIcon(string pathData, string color = null)
        {
            _path = pathData;
            _color = color;
        }

        private string Hex => _color ?? GlyphColor();

        /// <summary>Цвет значков темы клиента (<c>ColorScheme.GlyphColor</c> из Ascon.Pilot.Theme), например «#606161»; без темы - <see cref="FallbackGlyph"/>.</summary>
        public static string GlyphColor()
        {
            try
            {
                return ReadThemeColor() ?? FallbackGlyph;
            }
            catch (Exception)
            {
                return FallbackGlyph;
            }
        }

        // Отдельным методом: если сборки WPF нет (тесты без Windows), сбой загрузки типов случится при вызове и будет пойман выше.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static string ReadThemeColor()
        {
#if OPEN_TOOLS_NO_WPF
            return null;
#else
            var theme = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Ascon.Pilot.Theme");
            var type = theme?.GetType("Ascon.Pilot.Theme.ColorScheme.ColorScheme");
            var value = type?.GetProperty("GlyphColor", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (value is System.Windows.Media.Color color)
                return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            return null;
#endif
        }

        /// <summary>SVG значка с цветом темы (для <c>WithIcon(byte[])</c>).</summary>
        public byte[] ToSvg()
        {
            var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\"><path d=\"" + _path
                + "\" fill=\"none\" stroke=\"" + Hex + "\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>";
            return Encoding.UTF8.GetBytes(svg);
        }

#if !OPEN_TOOLS_NO_WPF
        /// <summary>Значок как картинка WPF (для <c>WithIcon(ImageSource)</c>): тот же контур и цвет, без разбора SVG.</summary>
        public ImageSource ToImage()
        {
            var brush = new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(Hex));
            brush.Freeze();
            var pen = new Pen(brush, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            pen.Freeze();
            var group = new DrawingGroup();
            // Невидимый прямоугольник 24 на 24 задаёт размер картинки, иначе он считался бы по контуру.
            group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new System.Windows.Rect(0, 0, 24, 24))));
            group.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(_path)));
            group.Freeze();
            var image = new DrawingImage(group);
            image.Freeze();
            return image;
        }
#endif

        /// <summary>Способ передачи значка клиенту (выбран по живой проверке: см. README протокола).</summary>
        public IMenuItemBuilder ApplyTo(IMenuItemBuilder item)
        {
            return item.WithIcon(ToSvg());
        }
    }

    /// <summary>Общий набор значков PilotOpenTools: один стиль (контур 1,8 пикселя на сетке 24, скруглённые концы), чтобы пункты разных модулей выглядели как одно целое.</summary>
    internal static class OpenToolsIcons
    {
        public static readonly OpenToolsIcon Root = new OpenToolsIcon("M9 7 V5.5 A1.5 1.5 0 0 1 10.5 4 H13.5 A1.5 1.5 0 0 1 15 5.5 V7 M4 9 A2 2 0 0 1 6 7 H18 A2 2 0 0 1 20 9 V17 A2 2 0 0 1 18 19 H6 A2 2 0 0 1 4 17 Z M4 12.5 H20 M10.5 12.5 V14.5 H13.5 V12.5", OpenToolsIcon.OnBarColor);
        public static readonly OpenToolsIcon Chat = new OpenToolsIcon("M5 5 H19 A2 2 0 0 1 21 7 V14 A2 2 0 0 1 19 16 H11 L7 20 V16 H5 A2 2 0 0 1 3 14 V7 A2 2 0 0 1 5 5 Z M8 9.5 H16 M8 12.5 H13");
        public static readonly OpenToolsIcon LookUp = new OpenToolsIcon("M2 12 C5 6.5 8.5 5 12 5 C15.5 5 19 6.5 22 12 C19 17.5 15.5 19 12 19 C8.5 19 5 17.5 2 12 Z M15 12 A3 3 0 1 1 9 12 A3 3 0 1 1 15 12 Z");
        public static readonly OpenToolsIcon LookSelected = new OpenToolsIcon("M18 12 A6 6 0 1 1 6 12 A6 6 0 1 1 18 12 Z M12 3 V6 M12 18 V21 M3 12 H6 M18 12 H21 M12 11 V13");
        public static readonly OpenToolsIcon LookDb = new OpenToolsIcon("M5 6 C5 4.5 8 3.5 12 3.5 C16 3.5 19 4.5 19 6 C19 7.5 16 8.5 12 8.5 C8 8.5 5 7.5 5 6 Z M5 6 V18 C5 19.5 8 20.5 12 20.5 C16 20.5 19 19.5 19 18 V6 M5 12 C5 13.5 8 14.5 12 14.5 C16 14.5 19 13.5 19 12");
        public static readonly OpenToolsIcon Search = new OpenToolsIcon("M17 10.5 A6.5 6.5 0 1 1 4 10.5 A6.5 6.5 0 1 1 17 10.5 Z M15.5 15.5 L21 21");
        public static readonly OpenToolsIcon Events = new OpenToolsIcon("M3 12 H7 L9.5 6 L13.5 18 L16 12 H21");
        public static readonly OpenToolsIcon Settings = new OpenToolsIcon("M4 7 H6 M10 7 H20 M10 7 A2 2 0 1 1 6 7 A2 2 0 1 1 10 7 Z M4 17 H14 M18 17 H20 M18 17 A2 2 0 1 1 14 17 A2 2 0 1 1 18 17 Z");
        public static readonly OpenToolsIcon Reports = new OpenToolsIcon("M6 3 H14 L19 8 V21 H6 Z M14 3 V8 H19 M9 17 V14 M12 17 V11.5 M15 17 V13");
        public static readonly OpenToolsIcon TestHost = new OpenToolsIcon("M9 3 H15 M10 3 V9 L5 18 A2 2 0 0 0 6.8 21 H17.2 A2 2 0 0 0 19 18 L14 9 V3 M7.5 15 H16.5");
        public static readonly OpenToolsIcon Dynamo = new OpenToolsIcon("M3 5 H9 V10 H3 Z M15 14 H21 V19 H15 Z M9 7.5 C12 7.5 12 16.5 15 16.5");
    }
}
