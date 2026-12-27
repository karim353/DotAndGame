using System.Collections.Immutable;
using static DotAndGame.Core.CardCatalog;
using static DotAndGame.Core.Effect;

namespace DotAndGame.Core;

public sealed partial class GameEngine
{
    // Повторный вход той же карты в цепочке обменов не запускает её эффект второй раз.
    private readonly HashSet<int> _triggered = [];

    private void Drop(int playerIndex, int card)
    {
        Players[playerIndex].Hand.Remove(card);
        DiscardPile.Add(card);
        Record(playerIndex, "Discard", "Сброс", card);
    }

    private void Leave(int playerIndex, int card, bool bounce = false)
    {
        Players[playerIndex].Stable.Remove(card);
        if (Get(card).Kind == CardType.Малыш)
        {
            Nursery.Add(card);
        }
        else if (bounce)
        {
            Players[playerIndex].Hand.Add(card);
        }
        else
        {
            DiscardPile.Add(card);
        }

        Record(playerIndex, bounce ? "Bounce" : "Destroy", bounce ? "Возврат" : "Уходит со стола", card);
    }

    private void ChooseCard(int playerIndex, string text, IEnumerable<int> cards, Action<int> picked)
    {
        RequestMove(playerIndex, GamePhase.Выбор, text);
        foreach (var card in cards)
        {
            _choices[new(MoveType.SelectCard, card)] = () => picked(card);
        }
    }

    private void ApplyEffects(int playerIndex, ImmutableArray<Effect> steps, Action done, CardDefinition? origin = null)
    {
        if (Finished())
        {
            return;
        }
        if (steps.Length == 0)
        {
            done();
            return;
        }

        // Next продолжает цепочку. done завершает её, если стоимость оплатить нельзя.
        void Next() => ApplyEffects(playerIndex, steps[1..], done, origin);
        var me = Players[playerIndex];
        var others = Seats.Where(i => i != playerIndex);
        var effect = steps[0];
        void Select(string question, IEnumerable<int> cards, Action<int> run)
        {
            ChooseCard(playerIndex, question, cards, run);
            if (_choices.Count == 0)
            {
                done();
            }
        }

        void Opponent(string question, Action<int> run)
        {
            RequestMove(playerIndex, GamePhase.Цель, question);
            foreach (var i in others)
            {
                if (effect != Pick || Players[i].Hand.Count > 0)
                {
                    _choices[new(MoveType.SelectTarget, -1, i)] = () =>
                    {
                        run(i);
                        Next();
                    };
                }
            }

            if (_choices.Count == 0)
            {
                done();
            }
        }

        var remote = others.SelectMany(i => Players[i].Stable).Where(card => CanTarget(card, effect));
        switch (effect)
        {
            case Optional:
                RequestMove(playerIndex, GamePhase.Выбор, origin == null ? "Использовать эффект?" : $"{origin.Name} · {origin.Text}");
                _choices[new(MoveType.Skip)] = done;
                _choices[new(MoveType.Accept)] = Next;
                break;
            case Choice:
                RequestMove(playerIndex, GamePhase.Выбор, "Выберите эффект");
                _choices[new(MoveType.DrawTwo)] = () => ApplyEffects(playerIndex, [Effect.Draw, Effect.Draw], Next);
                _choices[new(MoveType.Break)] = () => ApplyEffects(playerIndex, [Destroy], Next);
                break;
            case Effect.Draw:
                if (Draw(playerIndex))
                {
                    Next();
                }
                else
                {
                    done();
                }
                break;
            case Bonus:
                if (playerIndex == _turn)
                {
                    _actions++;
                }

                Next();
                break;
            case Shield:
                me.Shielded = true;
                Next();
                break;
            case Freeze:
                Opponent("Кто пропустит ход?", i => Players[i].Frozen = true);
                break;
            case Swap:
                Opponent("С кем обменяться рукой?", i => (me.Hand, Players[i].Hand) = (Players[i].Hand, me.Hand));
                break;
            case Pick:
                Opponent("У кого взять карту?", i =>
                {
                    var hand = Players[i].Hand;
                    var index = _random.Next(hand.Count);
                    me.Hand.Add(hand[index]);
                    hand.RemoveAt(index);
                });
                break;
            case Discard:
                Select("Сбросьте карту с руки", me.Hand, card =>
                {
                    Drop(playerIndex, card);
                    Next();
                });
                break;
            case Clean:
            case Sacrifice:
                Select(effect == Clean ? "Снимите штраф" : "Выберите жертву", me.Stable.Where(card => effect != Clean || Get(card).Kind == CardType.Штраф), card =>
                {
                    Leave(playerIndex, card);
                    Next();
                });
                break;
            case Destroy:
            case Bounce:
                Select(effect == Destroy ? "Уничтожьте карту" : "Верните карту владельцу", remote, card =>
                {
                    Leave(Owner(card), card, effect == Bounce);
                    Next();
                });
                break;
            case Baby:
                Select("Пригласите малыша", Nursery.DistinctBy(card => Get(card).Id), card =>
                {
                    Nursery.Remove(card);
                    EnterStable(playerIndex, card, Next);
                });
                break;
            case Recall:
            case Search:
            case RecruitBasic:
                var source = effect == Recall ? DiscardPile : Deck;
                bool Eligible(int card) => effect switch
                {
                    Recall => Get(card).Kind == CardType.Заклинание,
                    RecruitBasic => Get(card).Kind == CardType.Обычный,
                    _ => Get(card).IsAdultUnicorn
                };
                string hint = effect switch
                {
                    Recall => "Заклинание из сброса",
                    RecruitBasic => "Обычный единорог из колоды",
                    _ => "Единорог из колоды"
                };
                var available = source.Where(Eligible).Order().DistinctBy(card => Get(card).Id);
                Select(hint, available, card =>
                {
                    source.Remove(card);
                    if (effect != Recall)
                    {
                        ShuffleDeck();
                    }

                    Record(playerIndex, "Search", "Найдена карта", card);
                    if (effect == RecruitBasic)
                    {
                        EnterStable(playerIndex, card, Next);
                        return;
                    }
                    me.Hand.Add(card);
                    Next();
                });
                break;
            case Revive:
                Select("Единорог из сброса", DiscardPile.Where(card => Get(card).IsAdultUnicorn), card =>
                {
                    DiscardPile.Remove(card);
                    EnterStable(playerIndex, card, Next);
                });
                break;
            case Steal:
            case Trade:
                var unicorns = remote.Where(card => Get(card).IsUnicorn);
                Select("Выберите чужого единорога", unicorns, card =>
                {
                    if (effect == Trade)
                    {
                        OfferTrade(playerIndex, card, Next, done);
                        return;
                    }
                    Players[Owner(card)].Stable.Remove(card);
                    Record(playerIndex, "Steal", "Переход", card);
                    EnterStable(playerIndex, card, Next);
                });
                break;
            case Tax:
                var payers = new Queue<int>(others.Where(i => Players[i].Hand.Count > 0));
                CollectTax(payers, Next);
                break;
            default:
                // Пассивные свойства проверяются при выполнении соответствующего действия.
                Next();
                break;
        }
    }

    private int Owner(int card) => Array.FindIndex(Players, player => player.Stable.Contains(card));

    private bool CanTarget(int card, Effect effect)
    {
        if (effect == Bounce)
        {
            return true;
        }

        var owner = Players[Owner(card)];
        var definition = Get(card);
        if (owner.Shielded || definition.Effects.Contains(Ward))
        {
            return false;
        }
        return !definition.IsUnicorn || !owner.Has(Guard);
    }

    private void OfferTrade(int playerIndex, int taken, Action next, Action done)
    {
        int owner = Owner(taken);
        var mine = Players[playerIndex].Stable;
        var theirs = Players[owner].Stable;
        var candidates = mine.Where(card => Get(card).IsUnicorn);
        ChooseCard(playerIndex, "Кого отдать взамен?", candidates, given =>
        {
            mine.Remove(given);
            theirs.Remove(taken);
            theirs.Add(given);
            Record(owner, "Steal", "Обмен", given);
            EnterStable(playerIndex, taken, () =>
            {
                // Первый эффект мог уже переместить вторую карту.
                if (theirs.Contains(given))
                {
                    TriggerEntry(owner, given, next);
                }
                else
                {
                    next();
                }
            });
        });
        if (_choices.Count == 0)
        {
            done();
        }
    }

    private void CollectTax(Queue<int> payers, Action next)
    {
        if (!payers.TryDequeue(out int payer))
        {
            next();
            return;
        }
        ChooseCard(payer, "Сбросьте карту", Players[payer].Hand, card =>
        {
            Drop(payer, card);
            CollectTax(payers, next);
        });
    }
}
