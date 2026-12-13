using Base.Core;
using Base.Service;
using Purchases.Things;

namespace Purchases.Offers;

/// <param name="Price">As typed ("1.290,50"); empty means no price yet.</param>
public sealed record NewOffer(Guid ThingId, string Title, string Url, string Price, string Note);

/// <summary>Adds an offer to a thing of the person; the statement checks that the thing is theirs (DATA-03), else "not found".</summary>
[NoTool("W1 has no tool door yet")]
public sealed class CreateOffer : Service<NewOffer, Guid>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(NewOffer input) => Input.Offer(input.Title, input.Url, input.Price, input.Note).Check.Error;

    protected override async ValueTask<Result<Guid>> Run(Call<NewOffer> c)
    {
        var (title, url, cents, note, _) = Input.Offer(c.In.Title, c.In.Url, c.In.Price, c.In.Note);
        var id = Ids.New();
        var made = await c.Tx.ExecAsync("insert into offers (id, user_id, item_id, title, url, price_cents, note) select $1::uuid, $2::uuid, i.id, $4::text, $5::text, $6::bigint, $7::text from items i where i.id = $3 and i.user_id = $2", c.Ct, id, c.UserId, c.In.ThingId, title, url, cents, note);
        return made == 1 ? id : Error.NotFound();
    }
}
