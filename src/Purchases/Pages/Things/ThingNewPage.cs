using Base.Ui;
using Purchases.Rooms;

namespace Purchases.Things;

/// <summary>"New thing" as a dialog page (DIALOG-01): title, room, importance, quantity and note. A wrong input shows the form again with every wrong field named (FORM-02); a good one leads to the thing's page.</summary>
[Page("/things/new", "items.write")]
public sealed class ThingNewPage(CreateThing create, ListRooms rooms) : Page
{
    private IReadOnlyList<RoomRow> _rooms = [];
    private string _room = "";

    public override async ValueTask Load(PageContext c)
    {
        _room = c.Query("room") ?? "";
        var result = await c.Run(rooms, default);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _rooms = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(create, new NewThing(form.Get("title"), ThingViews.RoomOf(form.Get("room")), form.Get("note"), ThingViews.ImportanceOf(form.Get("importance")), ThingViews.QuantityOf(form.Get("quantity"))));
        return result.Ok ? PageResult.Redirect("/things/" + result.Value, "hint.thing_saved") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page) => page.Title("thing.new").AddDialog(ThingForm.Dialog("thing.new", "/things/new", "/", Form, "thing.add", _rooms, "", _room, "", "2", "1"));
}

/// <summary>The form of a thing, shared by the page of a new one and the page of an existing one.</summary>
internal static class ThingForm
{
    public static DialogCard Dialog(string titleKey, string action, string closeHref, FormState state, string saveKey, IReadOnlyList<RoomRow> rooms, string title, string room, string note, string importance, string quantity)
    {
        const string id = "dialog-form";
        var choices = new Choice[rooms.Count + 1];
        choices[0] = new Choice("", "room.none");
        for (var i = 0; i < rooms.Count; i++) choices[i + 1] = new Choice(rooms[i].Id.ToString("D"), "", null, rooms[i].Name);
        return new DialogCard(titleKey, closeHref,
            [new Form(action,
                new FormControl("title", "thing.col.title", state, maxLength: 200, start: title).Required().Hints("off"),
                new FormSelect("room", "thing.col.room", state, choices, room),
                new FormSelect("importance", "thing.col.importance", state, ThingViews.ImportanceChoices(), importance),
                new FormControl("quantity", "thing.col.quantity", state, ControlKind.Number, start: quantity).Range("1", "999"),
                new FormControl("note", "thing.col.note", state, ControlKind.Multiline, maxLength: 4000, start: note).Hint("thing.note_hint")) { Id = id }],
            [],
            [new LinkButton(closeHref, "common.cancel", ButtonKind.Quiet) { IconName = Ic.X }, new Button(saveKey, ButtonKind.Primary) { FormId = id, IconName = Ic.Check }]);
    }
}
