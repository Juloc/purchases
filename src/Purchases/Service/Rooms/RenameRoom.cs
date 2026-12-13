using Base.Core;
using Base.Service;

namespace Purchases.Rooms;

public sealed record RoomRename(Guid Id, string Name);

/// <summary>Renames a room of the person. The statement names the owner (DATA-03): another person's room is "not found".</summary>
[NoTool("W1 has no tool door yet")]
public sealed class RenameRoom : Service<RoomRename, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(RoomRename input) { var v = new Validator(); v.Text("name", input.Name, 80); return v.Error; }

    protected override async ValueTask<Result<None>> Run(Call<RoomRename> c)
    {
        var changed = await c.Tx.ExecAsync("update rooms set name = $3 where id = $1 and user_id = $2", c.Ct, c.In.Id, c.UserId, c.In.Name.Trim());
        return changed == 1 ? new None() : Error.NotFound();
    }
}
