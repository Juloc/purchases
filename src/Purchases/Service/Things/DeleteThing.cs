using Base.Core;
using Base.Service;

namespace Purchases.Things;

/// <summary>Deletes a thing of the person; its offers go with it (the composite key cascades). The statement names the owner (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class DeleteThing : Service<Guid, None>
{
    public override ServiceInfo Info => new(Op.Write, "items.write") { Danger = Danger.Dangerous };

    protected override async ValueTask<Result<None>> Run(Call<Guid> c)
    {
        var deleted = await c.Tx.ExecAsync("delete from items where id = $1 and user_id = $2", c.Ct, c.In, c.UserId);
        return deleted == 1 ? new None() : Error.NotFound();
    }
}
