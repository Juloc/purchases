using Base.Core;
using Base.Service;

namespace Purchases.Rooms;

/// <param name="Direction">-1 moves the room one place up, 1 one place down.</param>
public sealed record RoomMove(Guid Id, int Direction);

/// <summary>Moves a room one place up or down: the person's rooms are numbered again 0, 1, 2 in the new order, in one transaction. The statements name the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class ReorderRoom : Service<RoomMove, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override async ValueTask<Result<None>> Run(Call<RoomMove> c)
    {
        var ids = await c.Tx.QueryAsync("select id from rooms where user_id = $1 order by sort, id for update", static r => r.GetGuid(0), c.Ct, c.UserId);
        var at = ids.IndexOf(c.In.Id);
        if (at < 0) return Error.NotFound();
        var to = Math.Clamp(at + Math.Sign(c.In.Direction), 0, ids.Count - 1);
        (ids[at], ids[to]) = (ids[to], ids[at]);
        for (var i = 0; i < ids.Count; i++) await c.Tx.ExecAsync("update rooms set sort = $3 where id = $1 and user_id = $2", c.Ct, ids[i], c.UserId, i);
        return new None();
    }
}
