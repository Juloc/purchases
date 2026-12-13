using Base.Core;
using Base.Service;
using Purchases.Things;

namespace Purchases.Offers;

public sealed record OfferChange(Guid Id, string Title, string Url, string Price, string Note);

/// <summary>Changes an offer of the person. The statement names the owner (DATA-03): another person's offer is "not found".</summary>
[NoTool("W1 has no tool door yet")]
public sealed class UpdateOffer : Service<OfferChange, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(OfferChange input) => Input.Offer(input.Title, input.Url, input.Price, input.Note).Check.Error;

    protected override async ValueTask<Result<None>> Run(Call<OfferChange> c)
    {
        var (title, url, cents, note, _) = Input.Offer(c.In.Title, c.In.Url, c.In.Price, c.In.Note);
        var changed = await c.Tx.ExecAsync("update offers set title = $3, url = $4, price_cents = $5, note = $6 where id = $1 and user_id = $2", c.Ct, c.In.Id, c.UserId, title, url, cents, note);
        return changed == 1 ? new None() : Error.NotFound();
    }
}
