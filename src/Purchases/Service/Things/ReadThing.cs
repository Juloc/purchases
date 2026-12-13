using Base.Core;
using Base.Service;

namespace Purchases.Things;

/// <summary>One thing of the person with its offers (two statements, one call). Another person's thing is "not found" (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class ReadThing : Service<Guid, ThingDetail>
{
    public override ServiceInfo Info => new(Op.Read, "items.read");

    protected override async ValueTask<Result<ThingDetail>> Run(Call<Guid> c)
    {
        var things = await c.Sql.QueryAsync("""
            select i.id, i.room_id, coalesce(r.name, ''), i.title, i.note, i.importance, i.quantity, i.state, i.chosen_offer_id, i.paid_cents, i.bought_on
            from items i left join rooms r on r.id = i.room_id and r.user_id = i.user_id where i.id = $1 and i.user_id = $2
            """, static r => (Id: r.GetGuid(0), Room: r.IsDBNull(1) ? (Guid?)null : r.GetGuid(1), RoomName: r.GetString(2), Title: r.GetString(3), Note: r.GetString(4), Importance: (int)r.GetInt16(5), Quantity: (int)r.GetInt16(6), State: r.GetString(7),
                Chosen: r.IsDBNull(8) ? (Guid?)null : r.GetGuid(8), Paid: r.IsDBNull(9) ? (long?)null : r.GetInt64(9), On: r.IsDBNull(10) ? (DateOnly?)null : r.GetFieldValue<DateOnly>(10)), c.Ct, c.In, c.UserId);
        if (things.Count != 1) return Error.NotFound();
        var offers = await c.Sql.QueryAsync("select id, item_id, title, url, price_cents, note from offers where item_id = $1 and user_id = $2 order by price_cents nulls last, created_at, id", OfferMap.Row, c.Ct, c.In, c.UserId);
        var t = things[0];
        return new ThingDetail(t.Id, t.Room, t.RoomName, t.Title, t.Note, t.Importance, t.Quantity, t.State, t.Chosen, t.Paid, t.On, offers);
    }
}

internal static class OfferMap
{
    public static OfferRow Row(Npgsql.NpgsqlDataReader r) => new(r.GetGuid(0), r.GetGuid(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetInt64(4), r.GetString(5));
}
