using Base.Core;
using Base.Service;

namespace Purchases.Rooms;

/// <summary>Adds a room at the end of the person's rooms.</summary>
[NoTool("W1 has no tool door yet")]
public sealed class CreateRoom : Service<string, Guid>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(string input) { var v = new Validator(); v.Text("name", input, 80); return v.Error; }

    protected override async ValueTask<Result<Guid>> Run(Call<string> c)
    {
        var id = Ids.New();
        await c.Tx.ExecAsync("insert into rooms (id, user_id, name, sort) values ($1, $2, $3, coalesce((select max(sort) + 1 from rooms where user_id = $2), 0))", c.Ct, id, c.UserId, c.In.Trim());
        return id;
    }
}
