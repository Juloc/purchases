using Base.Core;
using Base.Service;
using Purchases.Things;

namespace Purchases.Offers;

/// <summary>One offer of the person (for its edit form and the question before deleting it). Another person's offer is "not found" (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class ReadOffer : Service<Guid, OfferRow>
{
    public override ServiceInfo Info => new(Op.Read, "items.read");

    protected override async ValueTask<Result<OfferRow>> Run(Call<Guid> c)
    {
        var rows = await c.Sql.QueryAsync("select id, item_id, title, url, price_cents, note from offers where id = $1 and user_id = $2", OfferMap.Row, c.Ct, c.In, c.UserId);
        return rows.Count == 1 ? rows[0] : Error.NotFound();
    }
}
