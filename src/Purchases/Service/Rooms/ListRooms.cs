using Base.Core;
using Base.Service;
using Purchases.Things;

namespace Purchases.Rooms;

/// <summary>The person's rooms in their order, each with how many things it holds. The statement names the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class ListRooms : Service<None, IReadOnlyList<RoomRow>>
{
    public override ServiceInfo Info => new(Op.Read, "items.read");

    protected override async ValueTask<Result<IReadOnlyList<RoomRow>>> Run(Call<None> c)
    {
        var rows = await c.Sql.QueryAsync("""
            select r.id, r.name, r.sort, (select count(*) from items i where i.room_id = r.id and i.user_id = r.user_id)::int
            from rooms r where r.user_id = $1 order by r.sort, r.id
            """, static r => new RoomRow(r.GetGuid(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3)), c.Ct, c.UserId);
        return rows;
    }
}

/// <summary>One room of the person, for the rename form. Another person's room is "not found".</summary>
[NoTool("W1 has no tool door yet")]
public sealed class ReadRoom : Service<Guid, RoomRow>
{
    public override ServiceInfo Info => new(Op.Read, "items.read");

    protected override async ValueTask<Result<RoomRow>> Run(Call<Guid> c)
    {
        var rows = await c.Sql.QueryAsync("""
            select r.id, r.name, r.sort, (select count(*) from items i where i.room_id = r.id and i.user_id = r.user_id)::int
            from rooms r where r.id = $1 and r.user_id = $2
            """, static r => new RoomRow(r.GetGuid(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3)), c.Ct, c.In, c.UserId);
        return rows.Count == 1 ? rows[0] : Error.NotFound();
    }
}
