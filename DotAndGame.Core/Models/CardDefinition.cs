using System.Collections.Immutable;

namespace DotAndGame.Core;

public record CardDefinition(int Id, string Name, CardType Kind, int Copies, string Text, params ImmutableArray<Effect> Effects)
{
    public bool IsAdultUnicorn => Kind is CardType.Обычный or CardType.Волшебный;
    public bool IsUnicorn => Kind == CardType.Малыш || IsAdultUnicorn;
}
