namespace Xmip.Gui.Surface;

/// <summary>One choice Settings offers: the word a store keeps and the page
/// carries, the name the button shows, and its tooltip.</summary>
public sealed record Offered(string Word, string Name, string Said);

/// <summary>
/// One of the operator's own choices, as every host keeps it and draws it
/// (ADR-0052, amendments 2026-11-12 and 2026-12-08): its key — the word the
/// Web host's address is asked by, the Desktop file's table and the frame's
/// <c>data-</c> attribute — its cookie, its name in Settings and the tooltip
/// saying what it is, and what it offers, the default first. A word kept
/// that the choice does not offer, or one kept under a key no choice has, is
/// read as the default, so a choice offered later, or one taken away, is
/// never an error.
/// </summary>
public interface IChoice
{
    /// <summary>The address's word, the file's table and the frame's
    /// attribute: <c>theme</c> is <c>data-theme</c>.</summary>
    public string Key { get; }

    /// <summary>Its name, as Settings heads its row.</summary>
    public string Name { get; }

    /// <summary>What it is, as its name's tooltip says.</summary>
    public string Said { get; }

    /// <summary>What it offers, the default first.</summary>
    public IReadOnlyList<Offered> Offers { get; }

    /// <summary>Whether Settings shows each choice's own color beside its
    /// name, so the color is seen before it is chosen.</summary>
    public bool Painted { get; }

    /// <summary>The cookie a browser keeps it in.</summary>
    public string Cookie { get; }

    /// <summary>The word in force where <paramref name="said"/> was kept: the
    /// one offered, else the default's.</summary>
    public string Word(string? said);

    /// <summary>What a store keeps for <paramref name="asked"/>: null, to
    /// take it away, for the default.</summary>
    public string? Kept(string? asked);
}

/// <summary>A choice among the values of <typeparamref name="T"/>, each offered
/// once, in the order offered, the first the default.</summary>
public sealed class Choice<T> : IChoice
    where T : struct, Enum
{
    private readonly (T Value, Offered Offer)[] _offered;

    /// <summary>A choice keyed <paramref name="key"/>, named
    /// <paramref name="name"/>, which <paramref name="said"/> says,
    /// offering <paramref name="offers"/>, the first the default;
    /// <paramref name="painted"/> where each shows its own color.</summary>
    public Choice(
        string key, string name, string said, bool painted, params (T, Offered)[] offers)
    {
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentOutOfRangeException.ThrowIfZero(offers.Length);
        Key = key;
        Name = name;
        Said = said;
        Painted = painted;
        _offered = offers;
        Offers = [.. offers.Select(each => each.Item2)];
    }

    /// <inheritdoc />
    public string Key { get; }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public string Said { get; }

    /// <inheritdoc />
    public IReadOnlyList<Offered> Offers { get; }

    /// <inheritdoc />
    public bool Painted { get; }

    /// <inheritdoc />
    public string Cookie => "xmip-" + Key;

    /// <summary>The default: the first offered.</summary>
    public T Default => _offered[0].Value;

    /// <inheritdoc />
    public string Word(string? said)
    {
        ReadOnlySpan<char> trimmed = said.AsSpan().Trim();

        foreach (Offered offer in Offers)
        {
            if (trimmed.SequenceEqual(offer.Word))
            {
                return offer.Word;
            }
        }

        return Offers[0].Word;
    }

    /// <inheritdoc />
    public string? Kept(string? asked)
    {
        string word = Word(asked);

        return word == Offers[0].Word ? null : word;
    }

    /// <summary>The word kept for <paramref name="value"/>.</summary>
    public string Word(T value)
    {
        return Offer(value).Word;
    }

    /// <summary>The name Settings shows for <paramref name="value"/>.</summary>
    public string Named(T value)
    {
        return Offer(value).Name;
    }

    /// <summary>The value <paramref name="said"/> names; the default where it
    /// names none offered.</summary>
    public T Read(string? said)
    {
        string word = Word(said);

        return _offered.First(each => each.Offer.Word == word).Value;
    }

    private Offered Offer(T value)
    {
        foreach ((T each, Offered offer) in _offered)
        {
            if (EqualityComparer<T>.Default.Equals(each, value))
            {
                return offer;
            }
        }

        return _offered[0].Offer;
    }
}
