using Base.Core;
using Base.Service;

namespace Purchases.Offers;

/// <summary>
/// Picks an offer: its thing keeps it as <c>chosen_offer_id</c> and is <c>chosen</c> (a bought or dropped thing keeps its state and only remembers the pick). Returns the id of the thing. Both rows are matched on the owner (DATA-03): another person's offer is "not found".
/// </summary>
[NoTool("W1 has no tool door yet")]
public sealed class PickOffer : Service<Guid, Guid>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override async ValueTask<Result<Guid>> Run(Call<Guid> c)
    {
        var rows = await c.Tx.QueryAsync("""
            update items i set chosen_offer_id = o.id, state = case when i.state in ('idea', 'chosen') then 'chosen' else i.state end, updated_at = now()
            from offers o where o.id = $1 and o.user_id = $2 and i.id = o.item_id and i.user_id = o.user_id returning i.id
            """, static r => r.GetGuid(0), c.Ct, c.In, c.UserId);
        return rows.Count == 1 ? rows[0] : Error.NotFound();
    }
}
