using Base.Core;
using Base.Service;

namespace Purchases.Rooms;

/// <summary>Deletes an empty room of the person. A room that still holds things is the conflict <c>room.not_empty</c>; another person's room is "not found" (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class DeleteRoom : Service<Guid, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write") { Danger = Danger.Dangerous };

    protected override async ValueTask<Result<None>> Run(Call<Guid> c)
    {
        var deleted = await c.Tx.ExecAsync("delete from rooms r where r.id = $1 and r.user_id = $2 and not exists (select 1 from items i where i.room_id = r.id and i.user_id = r.user_id)", c.Ct, c.In, c.UserId);
        if (deleted == 1) return new None();
        var exists = await c.Tx.QueryAsync("select 1 from rooms where id = $1 and user_id = $2", static r => r.GetInt32(0), c.Ct, c.In, c.UserId);
        return exists.Count == 1 ? Error.Conflict("room.not_empty", "The room still holds things.") : Error.NotFound();
    }
}
