using Base.Ui;
using Purchases.Things;

namespace Purchases.Rooms;

/// <summary>"Rename room" as a dialog page. Another person's room is 404 for the page and for the post.</summary>
[Page("/settings/rooms/{id:guid}/edit", "items.write")]
public sealed class RoomEditPage(ReadRoom read, RenameRoom rename) : Page
{
    private RoomRow _room = new(Guid.Empty, "", 0, 0);

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _room = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(rename, new RoomRename(c.RouteGuid("id") ?? Guid.Empty, form.Get("name")));
        return result.Ok ? PageResult.Redirect("/settings/rooms", "hint.room_changed") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page)
    {
        const string id = "dialog-form";
        page.Title("rooms.rename").AddDialog(new DialogCard("rooms.rename", "/settings/rooms",
            [new Form($"/settings/rooms/{_room.Id}/edit", new FormControl("name", "rooms.name", Form, maxLength: 80, start: _room.Name).Required().Hints("off")) { Id = id }],
            [],
            [new LinkButton("/settings/rooms", "common.cancel", ButtonKind.Quiet) { IconName = Ic.X }, new Button("common.save", ButtonKind.Primary) { FormId = id, IconName = Ic.Check }]));
    }
}

/// <summary>What the arrows of the rooms page post: <c>direction</c> -1 or 1. No page of its own (a get answers 405); another person's room is 404.</summary>
[Page("/settings/rooms/{id:guid}/move", "items.write", PostOnly = true, MaxBody = 4096)]
public sealed class RoomMovePage(ReorderRoom reorder) : Page
{
    public override ValueTask Load(PageContext c) => ValueTask.CompletedTask;
    public override void Define(PageBody page) { }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(reorder, new RoomMove(c.RouteGuid("id") ?? Guid.Empty, form.Get("direction") == "-1" ? -1 : 1));
        return result.Ok ? PageResult.Redirect("/settings/rooms") : PageResult.From(result.Error!);
    }
}

/// <summary>The question before an empty room is deleted, and the delete itself. A room that still holds things is refused with <c>room.not_empty</c>.</summary>
[Page("/settings/rooms/{id:guid}/delete", "items.write", MaxBody = 4096)]
public sealed class RoomDeletePage(ReadRoom read, DeleteRoom delete) : Page
{
    private RoomRow _room = new(Guid.Empty, "", 0, 0);

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _room = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(delete, c.RouteGuid("id") ?? Guid.Empty);
        return result.Ok ? PageResult.Redirect("/settings/rooms", "hint.room_deleted") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page) =>
        page.Title("rooms.delete_title").AddDialog(new Confirm("rooms.delete_title", "rooms.delete_text", "name", _room.Name, "common.delete", $"/settings/rooms/{_room.Id}/delete", "/settings/rooms") { IconName = Ic.Trash });
}
