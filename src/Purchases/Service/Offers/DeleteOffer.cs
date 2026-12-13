using Base.Core;
using Base.Service;

namespace Purchases.Offers;

/// <summary>Deletes an offer of the person. When it was the picked one, the pick goes and a chosen thing is an idea again (same transaction). Returns the id of the thing, for the way back. The statements name the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class DeleteOffer : Service<Guid, Guid>
{
    public override ServiceInfo Info => new(Op.Write, "items.write") { Danger = Danger.Dangerous };

    protected override async ValueTask<Result<Guid>> Run(Call<Guid> c)
    {
        await c.Tx.ExecAsync("update items set chosen_offer_id = null, state = case when state = 'chosen' then 'idea' else state end, updated_at = now() where chosen_offer_id = $1 and user_id = $2", c.Ct, c.In, c.UserId);
        var gone = await c.Tx.QueryAsync("delete from offers where id = $1 and user_id = $2 returning item_id", static r => r.GetGuid(0), c.Ct, c.In, c.UserId);
        return gone.Count == 1 ? gone[0] : Error.NotFound();
    }
}
