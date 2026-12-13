using Base.Core;
using Base.Service;
using Purchases.Logic;

namespace Purchases.Things;

/// <param name="State"><c>dropped</c> sets the thing aside; <c>idea</c> takes it back (it is <c>chosen</c> again when an offer is picked).</param>
public sealed record ThingStateChange(Guid Id, string State);

/// <summary>Drops a thing or takes it back. A bought thing is not changed here (<see cref="UndoBought"/> does that): the conflict <c>thing.bought</c>. The statement names the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class SetThingState : Service<ThingStateChange, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(ThingStateChange input) { var v = new Validator(); v.OneOf("state", input.State, [ThingState.Idea, ThingState.Dropped]); return v.Error; }

    protected override async ValueTask<Result<None>> Run(Call<ThingStateChange> c)
    {
        var changed = await c.Tx.ExecAsync("""
            update items set updated_at = now(), state = case when $3 = 'dropped' then 'dropped' when chosen_offer_id is not null then 'chosen' else 'idea' end
            where id = $1 and user_id = $2 and state <> 'bought'
            """, c.Ct, c.In.Id, c.UserId, c.In.State);
        if (changed == 1) return new None();
        var exists = await c.Tx.QueryAsync("select 1 from items where id = $1 and user_id = $2", static r => r.GetInt32(0), c.Ct, c.In.Id, c.UserId);
        return exists.Count == 1 ? Error.Conflict("thing.bought", "The thing is already bought.") : Error.NotFound();
    }
}
