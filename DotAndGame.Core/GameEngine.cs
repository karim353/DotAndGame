using static DotAndGame.Core.CardCatalog;
using static DotAndGame.Core.Effect;

namespace DotAndGame.Core;

public sealed partial class GameEngine
{
    internal static readonly int[] Seats = [0, 1, 2, 3];
    internal Player[] Players { get; } = Seats.Select(_ => new Player()).ToArray();
    internal List<int> Deck { get; } = [];
    internal List<int> DiscardPile { get; } = [];
    internal List<int> Nursery { get; } = [];
    internal List<int> Stack { get; } = [];

    private readonly List<GameEvent> _log = [];
    private readonly Random _random;
    private int _eventNumber;
    private int _turn;
    private int _actions;
    private GamePhase _phase;
    private string _hint = "";
    // Ключи уходят игроку как Legal. Только сервер хранит продолжение каждого решения.
    private readonly Dictionary<Move, Action> _choices = [];
    public int Round { get; private set; }
    public int Actor { get; private set; }
    public int? Winner { get; private set; }
    private Player Current => Players[_turn];

    public GameEngine(int? seed = null)
    {
        _random = seed is int s ? new(s) : new();
        foreach (var card in Enumerable.Range(0, CardCatalog.Count))
        {
            (Get(card).Kind == CardType.Малыш ? Nursery : Deck).Add(card);
        }

        ShuffleDeck();
        foreach (var i in Seats)
        {
            for (int j = 0; j < 5; j++)
            {
                Draw(i, false);
            }
        }

        _turn = _random.Next(4);
        Record(_turn, "Deal", "Карты розданы");
        ChooseStarter(0);
    }

    private void ChooseStarter(int seat)
    {
        if (seat == Players.Length)
        {
            BeginTurn();
            return;
        }

        ChooseCard(seat, "Выберите малыша для своего стойла", Nursery, card =>
        {
            Nursery.Remove(card);
            Players[seat].Stable.Add(card);
            Record(seat, "Enter", "Выбран малыш", card);
            ChooseStarter(seat + 1);
        });
    }

    public GameState View(int viewer)
    {
        if (viewer < 0 || viewer >= Players.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(viewer));
        }

        // В руки других игроков нельзя заглянуть даже через сетевой DTO.
        var players = Players.Select(player => player.View(Deck.Count == 0)).ToArray();
        Move[] legal = Actor == viewer ? _choices.Keys.ToArray() : [];
        return new GameState(_turn, Round, Actor, _phase, _hint, _actions, Deck.Count,
            Nursery.ToArray(), DiscardPile.ToArray(), Stack.ToArray(), players,
            Players[viewer].Hand.ToArray(), legal, Winner, _log.ToArray());
    }

    public bool Apply(int player, Move? move)
    {
        if (player != Actor || Winner != null || move == null || !_choices.TryGetValue(move, out var execute))
        {
            return false;
        }

        // Продолжение может сразу предложить новый выбор, поэтому очищаем старый до вызова.
        _choices.Clear();
        execute();
        return true;
    }

    private void Record(int playerIndex, string kind, string text, int card = -1)
    {
        _log.Insert(0, new(++_eventNumber, playerIndex, kind, text, card));
        if (_log.Count > 24)
        {
            _log.RemoveAt(_log.Count - 1);
        }
    }

    private void RequestMove(int actor, GamePhase stage, string question)
    {
        _choices.Clear();
        Actor = actor;
        _phase = stage;
        _hint = question;
    }

    private void ShuffleDeck()
    {
        int[] cards = Deck.ToArray();
        _random.Shuffle(cards);
        Deck.Clear();
        Deck.AddRange(cards);
    }

    private bool Draw(int playerIndex, bool record = true)
    {
        if (Deck.Count == 0)
        {
            return false;
        }

        Players[playerIndex].Hand.Add(Deck[^1]);
        Deck.RemoveAt(Deck.Count - 1);
        if (record)
        {
            Record(playerIndex, "Draw", "Добор карты");
        }

        return true;
    }

    private void BeginTurn()
    {
        _triggered.Clear();
        Round++;
        _actions = 1;
        Current.Shielded = false;
        if (Current.Frozen)
        {
            Current.Frozen = false;
            Record(_turn, "Skip", "Пропуск хода");
            NextTurn();
            return;
        }

        Record(_turn, "Turn", "Начало хода");
        var starts = Current.Stable.Select(Get).Where(definition => definition.Effects[0] == Start).ToArray();
        void Run(int index)
        {
            if (index < starts.Length)
            {
                ApplyEffects(_turn, starts[index].Effects[1..], () => Run(index + 1), starts[index]);
                return;
            }

            _triggered.Clear();
            if (Finished())
            {
                return;
            }

            RequestMove(_turn, GamePhase.Добор, "Возьмите карту из колоды");
            _choices[new(MoveType.DrawCard)] = () =>
            {
                Draw(_turn);
                OfferAction();
            };
        }

        Run(0);
    }

    private void OfferAction()
    {
        _triggered.Clear();
        if (Finished())
        {
            return;
        }

        if (_actions == 0)
        {
            if (Current.Hand.Count > Current.Limit)
            {
                ChooseCard(_turn, "Сбросьте лишнюю карту", Current.Hand, card =>
                {
                    Drop(_turn, card);
                    OfferAction();
                });
                return;
            }

            RequestMove(_turn, GamePhase.Завершение, "Передайте ход");
            _choices[new(MoveType.EndTurn)] = NextTurn;
            return;
        }

        RequestMove(_turn, GamePhase.Действие, "Сыграйте карту или возьмите ещё одну");
        _choices[new(MoveType.DrawCard)] = () =>
        {
            _actions--;
            Draw(_turn);
            OfferAction();
        };
        foreach (var card in Current.Hand)
        {
            var definition = Get(card);
            if (definition.Kind == CardType.Быстроножка || definition.Kind == CardType.Заклинание && Current.Has(Dry))
            {
                continue;
            }

            bool choosePlayer = definition.Kind is CardType.Бонус or CardType.Штраф;
            int[] targets = choosePlayer ? Seats : [_turn];
            foreach (int target in targets)
            {
                var move = new Move(MoveType.PlayCard, card, target);
                _choices[move] = () => PlayCard(card, target, choosePlayer);
            }
        }
    }

    private void PlayCard(int card, int target, bool choosePlayer)
    {
        _actions--;
        Current.Hand.Remove(card);
        Stack.Add(card);
        Record(_turn, "Play", choosePlayer ? $"В место {target + 1}" : "Розыгрыш", card);
        if (Current.Has(Silence))
        {
            ResolveStack(target);
        }
        else
        {
            AskForCounter(_turn, 1, target);
        }
    }

    private void AskForCounter(int last, int offset, int target)
    {
        for (; offset < 4; offset++)
        {
            int playerIndex = (last + offset) % 4;
            var answers = Players[playerIndex].Hand.Where(card => Get(card).Kind == CardType.Быстроножка).ToArray();
            if (Players[playerIndex].Has(Mute) || answers.Length == 0)
            {
                continue;
            }

            RequestMove(playerIndex, GamePhase.Ответ, "Отменить «" + Get(Stack[^1]).Name + "»?");
            _choices[new(MoveType.PassReaction)] = () => AskForCounter(last, offset + 1, target);
            foreach (var card in answers)
            {
                _choices[new(MoveType.CounterCard, card)] = () =>
                {
                    Players[playerIndex].Hand.Remove(card);
                    Stack.Add(card);
                    Record(playerIndex, "Counter", "Отмена", card);
                    AskForCounter(playerIndex, 1, target);
                };
            }

            return;
        }

        ResolveStack(target);
    }

    private void ResolveStack(int target)
    {
        var card = Stack[0];
        bool stopped = Stack.Count % 2 == 0;
        DiscardPile.AddRange(Stack.Skip(1));
        Stack.Clear();
        if (stopped)
        {
            DiscardPile.Add(card);
            Record(_turn, "Discard", "Карта отменена", card);
            OfferAction();
        }
        else if (Get(card).Kind == CardType.Заклинание)
        {
            // Заклинание остаётся на столе до конца эффекта, включая выбор цели.
            Stack.Add(card);
            Record(_turn, "Magic", "Заклинание", card);
            var definition = Get(card);
            ApplyEffects(_turn, definition.Effects, () =>
            {
                FinishSpell();
                OfferAction();
            }, definition);
        }
        else
        {
            EnterStable(target, card, OfferAction);
        }
    }

    private void FinishSpell()
    {
        if (Stack.Count == 1 && Get(Stack[0]).Kind == CardType.Заклинание)
        {
            DiscardPile.Add(Stack[0]);
            Stack.Clear();
        }
    }

    private void EnterStable(int playerIndex, int card, Action next)
    {
        Players[playerIndex].Stable.Add(card);
        Record(playerIndex, "Enter", "В стойле", card);
        if (Finished())
        {
            return;
        }
        TriggerEntry(playerIndex, card, next);
    }

    private void TriggerEntry(int playerIndex, int card, Action next)
    {
        if (!_triggered.Add(card))
        {
            next();
            return;
        }

        var definition = Get(card);
        if (definition.IsAdultUnicorn && definition.Effects[0] != Start)
        {
            ApplyEffects(playerIndex, definition.Effects, next, definition);
        }
        else
        {
            next();
        }
    }

    private void NextTurn()
    {
        _turn = (_turn + 1) % 4;
        BeginTurn();
    }

    internal bool Finished()
    {
        Winner = UnicornRules.Evaluate(Players, Deck.Count == 0);
        if (Winner is null)
        {
            return false;
        }

        FinishSpell();
        RequestMove(-1, GamePhase.Итог, Winner < 0 ? "Все проиграли" : "Победа");
        Record(Winner.Value, "Victory", _hint);
        return true;
    }
}
