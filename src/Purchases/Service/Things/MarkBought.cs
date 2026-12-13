using Base.Core;
using Base.Service;

namespace Purchases.Things;

/// <param name="Paid">The price paid for one piece, as typed ("1.290,50" or "1290.50").</param>
/// <param name="Day">The day of the purchase as <c>yyyy-MM-dd</c>.</param>
public sealed record Purchase(Guid Id, string Paid, string Day);

/// <summary>Marks a thing as bought with the price paid and the day. The statement names the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class MarkBought : Service<Purchase, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(Purchase input) => Input.Bought(input.Paid, input.Day).Check.Error;

    protected override async ValueTask<Result<None>> Run(Call<Purchase> c)
    {
        var (cents, day, _) = Input.Bought(c.In.Paid, c.In.Day);
        var changed = await c.Tx.ExecAsync("update items set state = 'bought', paid_cents = $3, bought_on = $4, updated_at = now() where id = $1 and user_id = $2", c.Ct, c.In.Id, c.UserId, cents, day);
        return changed == 1 ? new None() : Error.NotFound();
    }
}

/// <summary>Takes the purchase back: the paid price and the day go, the thing is <c>chosen</c> again when an offer is picked, else an idea.</summary>
[NoTool("W1 has no tool door yet")]
public sealed class UndoBought : Service<Guid, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override async ValueTask<Result<None>> Run(Call<Guid> c)
    {
        var changed = await c.Tx.ExecAsync("""
            update items set state = case when chosen_offer_id is not null then 'chosen' else 'idea' end, paid_cents = null, bought_on = null, updated_at = now()
            where id = $1 and user_id = $2 and state = 'bought'
            """, c.Ct, c.In, c.UserId);
        return changed == 1 ? new None() : Error.NotFound();
    }
}
