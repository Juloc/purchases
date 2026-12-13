using Base.Core;
using Base.Service;
using Purchases.Logic;

namespace Purchases.Things;

/// <param name="Filter"><c>open</c> (idea and chosen), <c>bought</c> or <c>all</c>; anything else is open.</param>
public sealed record OverviewQuery(string? Filter = null);

/// <summary>
/// The overview (the start page): every thing of the person with the prices it may take, in ONE statement; the sum rule (<see cref="Sums"/>) then gives each thing's price, each room's sums and the total.
/// The sums cover all things whatever the filter; the filter only picks which things are listed. A household list is small, so it is read whole up to 500 things (LIST-01 asks for a bound: this is it). The statement names the owner (DATA-03).
/// </summary>
[NoTool("W1 has no tool door yet")]
public sealed class ReadOverview : Service<OverviewQuery, Overview>
{
    public override ServiceInfo Info => new(Op.Read, "items.read");

    public const int MaxThings = 500;

    private sealed record Raw(Guid Id, Guid? RoomId, string RoomName, int RoomSort, string Title, string State, int Importance, int Quantity, int Offers, long? Paid, long? Chosen, long? Lowest);

    protected override async ValueTask<Result<Overview>> Run(Call<OverviewQuery> c)
    {
        var rows = await c.Sql.QueryAsync("""
            select i.id, i.room_id, coalesce(r.name, ''), coalesce(r.sort, 2147483647), i.title, i.state, i.importance, i.quantity,
                   (select count(*) from offers o where o.item_id = i.id and o.user_id = i.user_id)::int, i.paid_cents,
                   (select o.price_cents from offers o where o.id = i.chosen_offer_id and o.user_id = i.user_id),
                   (select min(o.price_cents) from offers o where o.item_id = i.id and o.user_id = i.user_id)
            from items i left join rooms r on r.id = i.room_id and r.user_id = i.user_id
            where i.user_id = $1
            order by coalesce(r.sort, 2147483647), i.room_id, i.importance desc, i.created_at, i.id
            limit $2
            """, static r => new Raw(r.GetGuid(0), r.IsDBNull(1) ? null : r.GetGuid(1), r.GetString(2), r.GetInt32(3), r.GetString(4), r.GetString(5), r.GetInt16(6), r.GetInt16(7), r.GetInt32(8),
                r.IsDBNull(9) ? null : r.GetInt64(9), r.IsDBNull(10) ? null : r.GetInt64(10), r.IsDBNull(11) ? null : r.GetInt64(11)), c.Ct, c.UserId, MaxThings);
        return Build(rows.Select(r => (r.RoomId, r.RoomName, Thing: new ThingRow(r.Id, r.RoomId, r.Title, r.State, r.Importance, r.Quantity, r.Offers, Sums.PriceOf(new Line(r.State, r.Quantity, r.Paid, r.Chosen, r.Lowest))), Line: new Line(r.State, r.Quantity, r.Paid, r.Chosen, r.Lowest))), c.In.Filter);
    }

    private static Overview Build(IEnumerable<(Guid? RoomId, string RoomName, ThingRow Thing, Line Line)> all, string? filter)
    {
        var list = all.ToList();
        var counts = new FilterCounts(list.Count(x => x.Line.State is ThingState.Idea or ThingState.Chosen), list.Count(x => x.Line.State == ThingState.Bought), list.Count);
        bool Shown(string state) => filter switch { "all" => true, "bought" => state == ThingState.Bought, _ => state is ThingState.Idea or ThingState.Chosen };
        var sections = new List<RoomSection>();
        foreach (var room in list.GroupBy(x => x.RoomId))      // the statement's order keeps the rooms in the person's order, the room-less things last
        {
            var shown = room.Where(x => Shown(x.Line.State)).Select(x => x.Thing).ToList();
            if (shown.Count > 0) sections.Add(new RoomSection(room.Key, room.First().RoomName, shown, Sums.Of(room.Select(x => x.Line))));
        }
        return new Overview(sections, Sums.Of(list.Select(x => x.Line)), counts);
    }
}
