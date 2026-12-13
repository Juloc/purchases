using Base.Ui;

namespace Purchases.Rooms;

/// <summary>
/// The rooms of the household (an area of the settings): the list in the person's order with up, down, rename and delete, and a form that adds one. Delete works only for an empty room; the page says how many things a room holds.
/// One service call (<see cref="ListRooms"/>) for the page, the form posts to the same address.
/// </summary>
[Page("/settings/rooms", "items.write")]
public sealed class RoomsPage(ListRooms list, CreateRoom create) : Page
{
    private IReadOnlyList<Things.RoomRow> _rooms = [];

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(list, default);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _rooms = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(create, form.Get("name"));
        return result.Ok ? PageResult.Redirect("/settings/rooms", "hint.room_saved") : PageResult.From(result.Error!);
    }

    private sealed class RoomList(IReadOnlyList<Things.RoomRow> rooms) : IComponent
    {
        public void Write(ref Html h)
        {
            for (var i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                h.Open(Tag.Div); h.Class("room-row"u8);
                h.Open(Tag.Div); h.Class("room-name"u8); h.Open(Tag.B); h.Text(r.Name); h.Close(Tag.B); h.Gap(); h.Open(Tag.Span); h.Class("muted"u8); h.T("rooms.count", ("n", r.ThingCount)); h.Close(Tag.Span); h.Close(Tag.Div);
                h.Open(Tag.Div); h.Class("cluster"u8);
                if (i > 0) PostButton.Write(ref h, $"/settings/rooms/{r.Id}/move", "rooms.up", ButtonKind.Quiet, Ic.Left, true, ("direction", "-1"));
                if (i < rooms.Count - 1) PostButton.Write(ref h, $"/settings/rooms/{r.Id}/move", "rooms.down", ButtonKind.Quiet, Ic.Right, true, ("direction", "1"));
                new LinkButton($"/settings/rooms/{r.Id}/edit", "common.edit", ButtonKind.Quiet) { IconName = Ic.Edit, IconOnly = true, Mini = true, Dialog = true }.Write(ref h);
                if (r.ThingCount == 0) new LinkButton($"/settings/rooms/{r.Id}/delete", "common.delete", ButtonKind.QuietDanger) { IconName = Ic.Trash, IconOnly = true, Mini = true, Dialog = true }.Write(ref h);
                h.Close(Tag.Div);
                h.Close(Tag.Div);
            }
        }
    }

    public override void Define(PageBody page)
    {
        page.Title("rooms.title").Sub("rooms.sub").Back("/settings").Layout("narrow stack");
        page.Add(new Card(null, _rooms.Count == 0 ? new El(Tag.P, new T("rooms.empty")).Class("muted") : new RoomList(_rooms)));
        page.Add(new Card("rooms.add", new Form("/settings/rooms", new FormControl("name", "rooms.name", Form, maxLength: 80).Required().Hints("off"), new Button("rooms.add_button", ButtonKind.Primary) { IconName = Ic.Plus })));
    }
}
