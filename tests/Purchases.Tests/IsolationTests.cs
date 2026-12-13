using Base.Core;
using Base.Service;
using Microsoft.Extensions.DependencyInjection;
using Purchases.Logic;
using Purchases.Offers;
using Purchases.Rooms;
using Purchases.Things;

namespace Purchases.Tests;

/// <summary>
/// DATA-03: a person's rows belong to that person. Person A makes a room, a thing and an offer; person B, with a real session of their own, asks the same services for A's rows (by the ids) and gets "not found" on every
/// read, update, pick and delete, and A's rows stay as they were. The calls go through the same door as a page (the request scope: caller, permission, input, then the service).
/// </summary>
public class IsolationTests
{
    private static Func<IServiceProvider, T> S<T>() where T : notnull => sp => sp.GetRequiredService<T>();

    /// <summary>Runs one service as the person of the session token, through the request scope (the door a page uses).</summary>
    private static async Task<Result<TOut>> As<TIn, TOut>(AppKit kit, string token, Func<IServiceProvider, Service<TIn, TOut>> service, TIn input)
    {
        await using var scope = kit.App.Services.CreateAsyncScope();
        var request = scope.ServiceProvider.GetRequiredService<RequestScope>();
        await request.ResolveCallerAsync(token, CancellationToken.None);
        return await request.Run(service(scope.ServiceProvider), input, CancellationToken.None);
    }

    private static void NotFound<T>(Result<T> r, string what)
    {
        Assert.False(r.Ok, what + " should not work for another person");
        Assert.Equal(ErrorKind.NotFound, r.Error!.Kind);
    }

    [Fact]
    public async Task Person_B_gets_not_found_for_A_room_thing_and_offer()
    {
        await using var kit = await AppKit.StartAsync(background: false);
        var a = await kit.AddPersonAsync("Person A", "admin");
        var b = await kit.AddPersonAsync("Person B", "admin");

        var room = (await As(kit, a.Token, S<CreateRoom>(), "Küche")).Value;
        var thing = (await As(kit, a.Token, S<CreateThing>(), new NewThing("Esstisch", room, "", 2, 1))).Value;
        var offer = (await As(kit, a.Token, S<CreateOffer>(), new NewOffer(thing, "Tisch Eiche", "https://shop.example.com/t", "1.290,50", ""))).Value;

        // rooms
        NotFound(await As(kit, b.Token, S<ReadRoom>(), room), "read room");
        NotFound(await As(kit, b.Token, S<RenameRoom>(), new RoomRename(room, "Gestohlen")), "rename room");
        NotFound(await As(kit, b.Token, S<ReorderRoom>(), new RoomMove(room, 1)), "move room");
        NotFound(await As(kit, b.Token, S<DeleteRoom>(), room), "delete room");
        // things
        NotFound(await As(kit, b.Token, S<ReadThing>(), thing), "read thing");
        NotFound(await As(kit, b.Token, S<UpdateThing>(), new ThingChange(thing, "Gestohlen", null, "", 2, 1)), "update thing");
        NotFound(await As(kit, b.Token, S<SetThingState>(), new ThingStateChange(thing, "dropped")), "drop thing");
        NotFound(await As(kit, b.Token, S<MarkBought>(), new Purchase(thing, "1", "2026-12-01")), "mark bought");
        NotFound(await As(kit, b.Token, S<UndoBought>(), thing), "undo bought");
        NotFound(await As(kit, b.Token, S<DeleteThing>(), thing), "delete thing");
        // a thing may not be put into, or an offer added to, what is not B's
        NotFound(await As(kit, b.Token, S<CreateThing>(), new NewThing("Mein Ding", room, "", 2, 1)), "create a thing in A's room");
        var mine = (await As(kit, b.Token, S<CreateThing>(), new NewThing("Mein Ding", null, "", 2, 1))).Value;
        NotFound(await As(kit, b.Token, S<UpdateThing>(), new ThingChange(mine, "Mein Ding", room, "", 2, 1)), "move own thing into A's room");
        NotFound(await As(kit, b.Token, S<CreateOffer>(), new NewOffer(thing, "Mein Angebot", "", "1", "")), "add an offer to A's thing");
        // offers
        NotFound(await As(kit, b.Token, S<ReadOffer>(), offer), "read offer");
        NotFound(await As(kit, b.Token, S<UpdateOffer>(), new OfferChange(offer, "Gestohlen", "", "1", "")), "update offer");
        NotFound(await As(kit, b.Token, S<PickOffer>(), offer), "pick offer");
        NotFound(await As(kit, b.Token, S<DeleteOffer>(), offer), "delete offer");

        // what B sees of the list is B's own
        var overview = (await As(kit, b.Token, S<ReadOverview>(), new OverviewQuery("all"))).Value;
        Assert.Equal(["Mein Ding"], overview.Sections.SelectMany(s => s.Things).Select(t => t.Title));

        // and A's rows are untouched
        var kept = (await As(kit, a.Token, S<ReadThing>(), thing)).Value;
        Assert.Equal("Esstisch", kept.Title);
        Assert.Equal(room, kept.RoomId);
        Assert.Equal(["Tisch Eiche"], kept.Offers.Select(o => o.Title));
        Assert.Equal(129_050, kept.Offers[0].PriceCents);
        Assert.Equal("Küche", (await As(kit, a.Token, S<ReadRoom>(), room)).Value.Name);
    }

    [Fact]
    public async Task A_person_can_pick_and_buy_and_the_sums_follow()
    {
        await using var kit = await AppKit.StartAsync(background: false);
        var a = await kit.AddPersonAsync("Person A", "admin");
        var thing = (await As(kit, a.Token, S<CreateThing>(), new NewThing("Sofa", null, "", 2, 2))).Value;
        var cheap = (await As(kit, a.Token, S<CreateOffer>(), new NewOffer(thing, "Billig", "", "500", ""))).Value;
        var dear = (await As(kit, a.Token, S<CreateOffer>(), new NewOffer(thing, "Teuer", "", "900,50", ""))).Value;

        var guess = (await As(kit, a.Token, S<ReadOverview>(), new OverviewQuery())).Value;
        Assert.Equal(new Totals(100_000, 0, true), guess.Total);        // the lowest offer, times two

        Assert.True((await As(kit, a.Token, S<PickOffer>(), dear)).Ok);
        Assert.True((await As(kit, a.Token, S<PickOffer>(), cheap)).Ok);          // picking another offer moves the pick
        var chosen = (await As(kit, a.Token, S<ReadThing>(), thing)).Value;
        Assert.Equal(cheap, chosen.ChosenOfferId);
        Assert.Equal(ThingState.Chosen, chosen.State);
        Assert.Equal(new Totals(100_000, 0, false), (await As(kit, a.Token, S<ReadOverview>(), new OverviewQuery())).Value.Total);

        Assert.True((await As(kit, a.Token, S<MarkBought>(), new Purchase(thing, "1.150,00", "2026-12-01"))).Ok);
        var bought = (await As(kit, a.Token, S<ReadOverview>(), new OverviewQuery("all"))).Value;
        Assert.Equal(new Totals(0, 230_000, false), bought.Total);          // the paid price, times two

        // deleting the picked offer takes only the pick away; the bought thing stays bought
        Assert.True((await As(kit, a.Token, S<DeleteOffer>(), cheap)).Ok);
        var after = (await As(kit, a.Token, S<ReadThing>(), thing)).Value;
        Assert.Null(after.ChosenOfferId);
        Assert.Equal(ThingState.Bought, after.State);
    }
}
