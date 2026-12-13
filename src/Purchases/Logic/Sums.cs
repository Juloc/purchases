namespace Purchases.Logic;

/// <summary>The four states of a thing (PLAN section 3); the words are what the table holds.</summary>
public static class ThingState
{
    public const string Idea = "idea", Chosen = "chosen", Bought = "bought", Dropped = "dropped";
    public static readonly string[] All = [Idea, Chosen, Bought, Dropped];
}

/// <summary>What a thing is worth: whole cents and whether the price is only a guess (the lowest offer, shown as "ca.").</summary>
public readonly record struct Price(long Cents, bool Approx);

/// <summary>What the sum rule needs of one thing: its state, how many, and the three prices it may take.</summary>
public readonly record struct Line(string State, int Quantity, long? PaidCents, long? ChosenCents, long? LowestCents);

/// <summary>The sums of a set of things: what is still open (idea and chosen) and what is bought; <see cref="OpenApprox"/> says that an open price is a guess.</summary>
public readonly record struct Totals(long OpenCents, long BoughtCents, bool OpenApprox);

/// <summary>
/// The sum rule of PLAN section 3, pure logic: the price of a thing is the paid price if it is bought, else the picked offer's, else the lowest offer's (a guess, "ca."), times the quantity.
/// Open is idea plus chosen, bought is bought, dropped counts nowhere. A thing with no price at all counts as nothing.
/// </summary>
public static class Sums
{
    public static Price? PriceOf(Line line)
    {
        long? each; var approx = false;
        if (line.State == ThingState.Bought && line.PaidCents is { } paid) each = paid;
        else if (line.ChosenCents is { } chosen) each = chosen;
        else if (line.LowestCents is { } lowest) { each = lowest; approx = true; }
        else each = null;
        return each is { } c ? new Price(c * Math.Max(line.Quantity, 1), approx) : null;
    }

    public static Totals Of(IEnumerable<Line> lines)
    {
        long open = 0, bought = 0; var approx = false;
        foreach (var line in lines)
        {
            if (line.State == ThingState.Dropped) continue;
            if (PriceOf(line) is not { } p) continue;
            if (line.State == ThingState.Bought) bought += p.Cents;
            else { open += p.Cents; approx |= p.Approx; }
        }
        return new Totals(open, bought, approx);
    }
}
