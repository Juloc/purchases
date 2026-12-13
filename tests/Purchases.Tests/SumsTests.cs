using Purchases.Logic;

namespace Purchases.Tests;

/// <summary>The sum rule of PLAN section 3 as pure logic: no database, no page.</summary>
public class SumsTests
{
    private static Line L(string state, int quantity = 1, long? paid = null, long? chosen = null, long? lowest = null) => new(state, quantity, paid, chosen, lowest);

    [Fact]
    public void A_bought_thing_counts_with_the_paid_price_not_the_offers()
    {
        var price = Sums.PriceOf(L(ThingState.Bought, paid: 120_000, chosen: 129_000, lowest: 84_900));
        Assert.Equal(new Price(120_000, false), price);
    }

    [Fact]
    public void A_picked_offer_is_exact_and_wins_over_the_lowest()
    {
        Assert.Equal(new Price(129_000, false), Sums.PriceOf(L(ThingState.Chosen, chosen: 129_000, lowest: 84_900)));
    }

    [Fact]
    public void Without_a_pick_the_lowest_offer_counts_and_is_a_guess()
    {
        Assert.Equal(new Price(84_900, true), Sums.PriceOf(L(ThingState.Idea, lowest: 84_900)));
    }

    [Fact]
    public void A_thing_without_any_price_has_none()
    {
        Assert.Null(Sums.PriceOf(L(ThingState.Idea)));
    }

    [Fact]
    public void The_quantity_multiplies_every_kind_of_price()
    {
        Assert.Equal(new Price(48_000, true), Sums.PriceOf(L(ThingState.Idea, 4, lowest: 12_000)));
        Assert.Equal(new Price(48_000, false), Sums.PriceOf(L(ThingState.Chosen, 4, chosen: 12_000)));
        Assert.Equal(new Price(40_000, false), Sums.PriceOf(L(ThingState.Bought, 4, paid: 10_000, chosen: 12_000)));
    }

    [Fact]
    public void Open_is_idea_and_chosen_bought_is_bought_and_dropped_counts_nowhere()
    {
        var totals = Sums.Of([
            L(ThingState.Idea, lowest: 10_000),                  // open, a guess
            L(ThingState.Chosen, 2, chosen: 5_000),              // open, 100,00
            L(ThingState.Bought, paid: 7_000, chosen: 9_000),    // bought
            L(ThingState.Dropped, chosen: 99_900),               // nowhere
            L(ThingState.Idea),                                  // no price, nothing
        ]);
        Assert.Equal(new Totals(20_000, 7_000, true), totals);
    }

    [Fact]
    public void The_open_sum_is_exact_when_no_open_price_is_a_guess()
    {
        Assert.False(Sums.Of([L(ThingState.Chosen, chosen: 1_000), L(ThingState.Bought, paid: 500, lowest: 100)]).OpenApprox);
    }

    [Fact]
    public void A_guess_that_is_dropped_does_not_make_the_sum_a_guess()
    {
        Assert.False(Sums.Of([L(ThingState.Dropped, lowest: 1_000), L(ThingState.Chosen, chosen: 1_000)]).OpenApprox);
    }

    [Fact]
    public void An_empty_list_sums_to_nothing()
    {
        Assert.Equal(new Totals(0, 0, false), Sums.Of([]));
    }
}
