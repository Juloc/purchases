using Base.Core;
using Base.Service;

namespace Purchases.Things;

public sealed record NewThing(string Title, Guid? RoomId, string Note, int Importance, int Quantity);

/// <summary>Adds a thing to buy. The room, when given, must be the person's own: the statement checks it, so a foreign room is "not found" (DATA-03).</summary>
[NoTool("W1 has no tool door yet")]
public sealed class CreateThing : Service<NewThing, Guid>
{
    public override ServiceInfo Info => new(Op.Write, "items.write");

    protected override Error? Validate(NewThing input) => Input.Thing(input.Title, input.Note, input.Importance, input.Quantity).Check.Error;

    protected override async ValueTask<Result<Guid>> Run(Call<NewThing> c)
    {
        var (title, note, importance, quantity, _) = Input.Thing(c.In.Title, c.In.Note, c.In.Importance, c.In.Quantity);
        var id = Ids.New();
        var made = await c.Tx.ExecAsync("""
            insert into items (id, user_id, room_id, title, note, importance, quantity)
            select $1::uuid, $2::uuid, $3::uuid, $4::text, $5::text, $6::smallint, $7::smallint where $3::uuid is null or exists (select 1 from rooms where id = $3 and user_id = $2)
            """, c.Ct, id, c.UserId, c.In.RoomId, title, note, (short)importance, (short)quantity);
        return made == 1 ? id : Error.NotFound();
    }
}
