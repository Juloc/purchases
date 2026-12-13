using Base.Core;
using Base.Service;

namespace Purchases.Things;

public sealed record ThingChange(Guid Id, string Title, Guid? RoomId, string Note, int Importance, int Quantity);

/// <summary>Changes title, room, note, importance and quantity of a thing of the person. The thing and the room are both checked against the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class UpdateThing : Service<ThingChange, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(ThingChange input) => Input.Thing(input.Title, input.Note, input.Importance, input.Quantity).Check.Error;

    protected override async ValueTask<Result<None>> Run(Call<ThingChange> c)
    {
        var (title, note, importance, quantity, _) = Input.Thing(c.In.Title, c.In.Note, c.In.Importance, c.In.Quantity);
        var changed = await c.Tx.ExecAsync("""
            update items set title = $3, room_id = $4, note = $5, importance = $6, quantity = $7, updated_at = now()
            where id = $1 and user_id = $2 and ($4::uuid is null or exists (select 1 from rooms where id = $4 and user_id = $2))
            """, c.Ct, c.In.Id, c.UserId, title, c.In.RoomId, note, (short)importance, (short)quantity);
        return changed == 1 ? new None() : Error.NotFound();
    }
}
