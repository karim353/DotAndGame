namespace DotAndGame.Core;

public static class CardCatalog
{
    public const string Label = "Семь единорогов";
    private const string BabyText = "Начинает в стойле. При уходе за пределы стола возвращается в ясли.";
    private const string BasicText = "Один единорог без особых способностей.";

    // Id описывает карту в каталоге и связывает её с иллюстрацией.
    // Номер физического экземпляра зависит от порядка записей и количества копий.
    public static IReadOnlyList<CardDefinition> All { get; } = Array.AsReadOnly<CardDefinition>(
    [
        new(0, "Искра", CardType.Малыш, 1, BabyText, Effect.None),
        new(1, "Север", CardType.Малыш, 1, BabyText, Effect.None),
        new(2, "Росинка", CardType.Малыш, 1, BabyText, Effect.None),
        new(3, "Нимфа", CardType.Малыш, 1, BabyText, Effect.None),

        new(4, "Кармин", CardType.Волшебный, 2, "Возьми карту.", Effect.Draw),
        new(5, "Индиго", CardType.Волшебный, 2, "Не может быть уничтожен или похищен.", Effect.Ward),
        new(6, "Аврора", CardType.Волшебный, 2, "Сними один свой штраф.", Effect.Clean),
        new(7, "Аметист", CardType.Волшебный, 2, "Соверши ещё одно действие в свой ход.", Effect.Bonus),
        new(8, "Леди Руж", CardType.Волшебный, 2, "Укради единорога из чужого стойла.", Effect.Steal),
        new(9, "Соната", CardType.Волшебный, 2, "Верни чужую карту со стола владельцу.", Effect.Bounce),
        new(10, "Лунный барон", CardType.Волшебный, 2, "Поставь обычного единорога из колоды в стойло. Перемешай колоду.", Effect.RecruitBasic),
        new(11, "Тень", CardType.Волшебный, 2, "Забери случайную карту из руки соперника.", Effect.Pick),
        new(12, "Шёлк", CardType.Волшебный, 2, "Верни заклинание из сброса в руку.", Effect.Recall),
        new(13, "Сирин", CardType.Волшебный, 2, "Обменяй своего единорога на чужого.", Effect.Trade),
        new(14, "Вереск", CardType.Волшебный, 2, "Пригласи малыша из яслей.", Effect.Baby),
        new(15, "Фантом", CardType.Волшебный, 2, "Можно сбросить карту, чтобы уничтожить чужую карту со стола.", Effect.Optional, Effect.Discard, Effect.Destroy),
        new(16, "Роза ветров", CardType.Волшебный, 2, "Найди единорога в колоде и перемешай её.", Effect.Search),
        new(17, "Королева льда", CardType.Волшебный, 2, "Выбери соперника. Он пропустит ближайший ход.", Effect.Freeze),
        new(18, "Лотос", CardType.Волшебный, 2, "Верни единорога из сброса в стойло. Примени его эффект.", Effect.Revive),
        new(19, "Сумерки", CardType.Волшебный, 2, "На твои розыгрыши нельзя ответить отменой.", Effect.Silence),
        new(20, "Шиповник", CardType.Волшебный, 2, "В начале хода можно взять карту и сбросить одну.", Effect.Start, Effect.Optional, Effect.Draw, Effect.Discard),
        new(21, "Стелла", CardType.Волшебный, 2, "В начале хода можно пожертвовать картой ради малыша.", Effect.Start, Effect.Optional, Effect.Sacrifice, Effect.Baby),
        new(22, "Фея сада", CardType.Волшебный, 2, "Возьми две карты и сбрось одну.", Effect.Draw, Effect.Draw, Effect.Discard),
        new(23, "Чешир", CardType.Волшебный, 2, "Поменяйся рукой с соперником.", Effect.Swap),

        new(24, "Клубный вход", CardType.Заклинание, 2, "Пригласи малыша из яслей и получи ещё одно действие.", Effect.Baby, Effect.Bonus),
        new(25, "Полуночный вальс", CardType.Заклинание, 2, "Обменяй своего единорога на чужого. Затем возьми карту.", Effect.Trade, Effect.Draw),
        new(26, "Алый занавес", CardType.Заклинание, 3, "Уничтожь чужую карту со стола.", Effect.Destroy),
        new(27, "Лунная сделка", CardType.Заклинание, 3, "Пожертвуй картой из стойла, затем укради единорога.", Effect.Sacrifice, Effect.Steal),
        new(28, "Обратный билет", CardType.Заклинание, 3, "Верни до двух чужих карт со стола владельцам.", Effect.Optional, Effect.Bounce, Effect.Optional, Effect.Bounce),
        new(29, "Гость из тумана", CardType.Заклинание, 3, "Верни единорога из сброса в стойло. Примени его эффект.", Effect.Revive),
        new(30, "Цветной сон", CardType.Заклинание, 3, "Возьми три карты и сбрось одну.", Effect.Draw, Effect.Draw, Effect.Draw, Effect.Discard),
        new(31, "Хитрый план", CardType.Заклинание, 3, "Выбери одно из двух. Возьми две карты или уничтожь чужую карту.", Effect.Choice),
        new(32, "Потайная дверь", CardType.Заклинание, 3, "Найди единорога в колоде. Перемешай её и получи действие.", Effect.Search, Effect.Bonus),
        new(33, "Перемена мест", CardType.Заклинание, 3, "Обменяйся рукой с соперником и возьми карту.", Effect.Swap, Effect.Draw),
        new(34, "Час пик", CardType.Заклинание, 3, "Каждый соперник сбрасывает одну карту на свой выбор.", Effect.Tax),
        new(35, "Звёздная пыль", CardType.Заклинание, 3, "Защити стойло от уничтожения и кражи до начала своего хода. Возьми карту.", Effect.Shield, Effect.Draw),

        new(36, "Ключ от ложи", CardType.Бонус, 2, "В начале своего хода возьми карту.", Effect.Start, Effect.Draw),
        new(37, "Бархатный плащ", CardType.Бонус, 2, "Твоих единорогов нельзя украсть или уничтожить.", Effect.Guard),
        new(38, "Тайный карман", CardType.Бонус, 2, "Лимит руки увеличен на две карты.", Effect.Pocket),
        new(39, "Золотой пропуск", CardType.Бонус, 2, "В начале хода получи дополнительное действие.", Effect.Start, Effect.Bonus),
        new(40, "Зеркальный зал", CardType.Бонус, 2, "В начале хода можно сбросить карту ради малыша.", Effect.Start, Effect.Optional, Effect.Discard, Effect.Baby),

        new(41, "Тихий час", CardType.Штраф, 2, "Нельзя играть отмены.", Effect.Mute),
        new(42, "Чёрная метка", CardType.Штраф, 2, "Лимит руки уменьшен на две карты.", Effect.Small),
        new(43, "Входной взнос", CardType.Штраф, 2, "В начале хода сбрось карту.", Effect.Start, Effect.Discard),
        new(44, "Дымка", CardType.Штраф, 2, "Твои малыши не учитываются при подсчёте единорогов.", Effect.Fog),
        new(45, "Закрытый бар", CardType.Штраф, 2, "Нельзя играть заклинания.", Effect.Dry),

        new(46, "Антракт", CardType.Быстроножка, 12, "Отмени розыгрыш или последнюю отмену.", Effect.Counter),

        new(47, "Облачко", CardType.Малыш, 1, BabyText, Effect.None),
        new(48, "Пломбир", CardType.Малыш, 1, BabyText, Effect.None),
        new(49, "Мята", CardType.Малыш, 1, BabyText, Effect.None),
        new(50, "Блик", CardType.Малыш, 1, BabyText, Effect.None),
        new(51, "Кнопка", CardType.Малыш, 1, BabyText, Effect.None),
        new(52, "Лучик", CardType.Малыш, 1, BabyText, Effect.None),
        new(53, "Трюфель", CardType.Малыш, 1, BabyText, Effect.None),
        new(54, "Вишня", CardType.Малыш, 1, BabyText, Effect.None),
        new(55, "Клевер", CardType.Малыш, 1, BabyText, Effect.None),

        new(56, "Янтарь", CardType.Обычный, 2, BasicText, Effect.None),
        new(57, "Сапфир", CardType.Обычный, 2, BasicText, Effect.None),
        new(58, "Опал", CardType.Обычный, 2, BasicText, Effect.None),
        new(59, "Жемчужина", CardType.Обычный, 2, BasicText, Effect.None),
    ]);

    private static readonly CardDefinition[] Instances = All.SelectMany(d => Enumerable.Repeat(d, d.Copies)).ToArray();
    public static int Count => Instances.Length;
    public static int NurseryCount { get; } = Instances.Count(c => c.Kind == CardType.Малыш);
    public static int MainCount => Count - NurseryCount;
    public static CardDefinition Get(int instance) => Instances[instance];

    public static string Fingerprint { get; } = ComputeFingerprint(All, UnicornRules.Revision);

    internal static string ComputeFingerprint(IEnumerable<CardDefinition> definitions, string revision)
    {
        var entries = definitions.Select(d => new
        {
            d.Id, d.Name, Type = d.Kind.ToString(), d.Copies, d.Text,
            Steps = d.Effects.Select(e => e.ToString())
        });
        var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { revision, entries });
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }
}
