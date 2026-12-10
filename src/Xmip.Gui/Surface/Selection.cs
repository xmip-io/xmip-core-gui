using Xmip.Operate;

namespace Xmip.Gui.Surface;

/// <summary>
/// The objects a view's rows have selected for an action (ADR-0052,
/// amendment 2026-12-09): what the shared action bar acts on, whatever view
/// found them. An object is held by its type, its node and what it is called
/// there, never by the record read, so a selection outlives the view reading
/// again as its publications tick: what is acted on is the object as it is
/// listed now, in the state it is found in now.
/// </summary>
public sealed class Selection
{
    private readonly HashSet<string> _held = [with(StringComparer.Ordinal)];

    /// <summary>How many objects are selected, listed now or not.</summary>
    public int Count => _held.Count;

    /// <summary>Whether <paramref name="one"/> is selected.</summary>
    public bool Has(IActionable one)
    {
        return _held.Contains(Key(one));
    }

    /// <summary>Select <paramref name="one"/>, or let it go.</summary>
    public void Set(IActionable one, bool selected)
    {
        if (selected)
        {
            _held.Add(Key(one));
        }
        else
        {
            _held.Remove(Key(one));
        }
    }

    /// <summary>Whether every one of <paramref name="shown"/> is selected,
    /// and there is one.</summary>
    public bool HasAll(IEnumerable<IActionable> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);

        bool any = false;

        foreach (IActionable one in shown)
        {
            if (!Has(one))
            {
                return false;
            }

            any = true;
        }

        return any;
    }

    /// <summary>Select every one of <paramref name="shown"/>, or let every
    /// one go.</summary>
    public void SetAll(IEnumerable<IActionable> shown, bool selected)
    {
        ArgumentNullException.ThrowIfNull(shown);

        foreach (IActionable one in shown)
        {
            Set(one, selected);
        }
    }

    /// <summary>Let every object go.</summary>
    public void Clear()
    {
        _held.Clear();
    }

    /// <summary>The selected among <paramref name="listed"/>, as listed now,
    /// in their order.</summary>
    public IReadOnlyList<IActionable> Of(IEnumerable<IActionable> listed)
    {
        ArgumentNullException.ThrowIfNull(listed);

        List<IActionable> selected = [];

        foreach (IActionable one in listed)
        {
            if (Has(one))
            {
                selected.Add(one);
            }
        }

        return selected;
    }

    // An object by its type, its node and what it is called there: the
    // three that name it (action::Actionable).
    private static string Key(IActionable one)
    {
        ArgumentNullException.ThrowIfNull(one);

        return $"{one.TypeNumber}\u001f{one.Node}\u001f{one.Target}";
    }
}
