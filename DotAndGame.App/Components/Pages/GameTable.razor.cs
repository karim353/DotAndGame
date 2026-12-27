using Microsoft.AspNetCore.Components;
using DotAndGame.Protocol;
using DotAndGame.Core;

namespace DotAndGame.App.Components.Pages;

public partial class GameTable
{
    [Parameter, EditorRequired]
    public GameStateMessage Room { get; set; } = null!;

    [Parameter]
    public EventCallback<Move> OnMove { get; set; }

    [Parameter]
    public EventCallback OnMenu { get; set; }

    [Parameter]
    public long Ping { get; set; }

    private GameState Board => Room.Game!;
    private int ActiveSeat => Board.Actor >= 0 ? Board.Actor : Board.Turn;
    private static CardDefinition Get(int id) => CardCatalog.Get(id);

    private bool Mine => Board.Actor == Room.Me;

    private Move? Draw => Board.Legal.FirstOrDefault(x => x.Type == MoveType.DrawCard);

    private int _selected = -1;
    private bool _dragging;
    private int? _inspected;
    private string _pile = "";
    private long _revision;

    protected override void OnParametersSet()
    {
        if (_revision == Room.Revision)
        {
            return;
        }

        _revision = Room.Revision;
        if (Mine)
        {
            _pile = "";
            _inspected = null;
        }

        if (!Board.Hand.Contains(_selected) || _dragging || Board.Winner != null)
        {
            ClearSelection();
        }
    }

    private void ClearSelection()
    {
        _selected = -1;
        _dragging = false;
    }

    private void Inspect(int card)
    {
        _selected = _selected == card ? -1 : card;
        _dragging = false;
    }

    private void StartDrag(int card)
    {
        _selected = card;
        _dragging = true;
    }

    private string Owner(int card)
    {
        var i = Array.FindIndex(Board.Players, x => x.Stable.Contains(card));
        return i < 0 ? "" : Room.People[i].Name;
    }

    private string Label(Move m) => m.Type switch
    {
        MoveType.PassReaction => "Пас",
        MoveType.CounterCard => Get(m.Card).Name,
        MoveType.SelectTarget => Room.People[m.Target].Name,
        MoveType.Skip => "Отказаться",
        MoveType.Accept => "Использовать",
        MoveType.DrawTwo => "Взять две",
        MoveType.Break => "Уничтожить",
        _ => m.Type.ToString()
    };

    private bool HasTarget(int i) => _selected >= 0 && Board.Legal.Contains(new Move(MoveType.PlayCard, _selected, i));

    private Task SeatClickAsync(int i)
    {
        if (HasTarget(i))
        {
            return PlayAsync(new(MoveType.PlayCard, _selected, i));
        }

        _inspected = i;
        return Task.CompletedTask;
    }

    private Task DropAsync(int i)
    {
        if (_dragging && HasTarget(i))
        {
            return PlayAsync(new(MoveType.PlayCard, _selected, i));
        }

        ClearSelection();
        return Task.CompletedTask;
    }

    private Task PlayAsync(Move m)
    {
        ClearSelection();
        return OnMove.InvokeAsync(m);
    }
}
