using Base.Ui;

namespace Purchases.Things;

/// <summary>What the buttons of a thing's page post: take the purchase back. No page of its own (a get answers 405); another person's thing is 404.</summary>
[Page("/things/{id:guid}/unbuy", "items.write", PostOnly = true, MaxBody = 4096)]
public sealed class ThingUnbuyPage(UndoBought undo) : Page
{
    public override ValueTask Load(PageContext c) => ValueTask.CompletedTask;
    public override void Define(PageBody page) { }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(undo, id);
        return result.Ok ? PageResult.Redirect("/things/" + id, "hint.thing_unbought") : PageResult.From(result.Error!);
    }
}

/// <summary>Drops a thing (<c>state=dropped</c>) or takes it back (<c>state=idea</c>). No page of its own (a get answers 405); another person's thing is 404.</summary>
[Page("/things/{id:guid}/state", "items.write", PostOnly = true, MaxBody = 4096)]
public sealed class ThingStatePage(SetThingState set) : Page
{
    public override ValueTask Load(PageContext c) => ValueTask.CompletedTask;
    public override void Define(PageBody page) { }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var state = form.Get("state");
        var result = await c.Run(set, new ThingStateChange(id, state));
        if (!result.Ok) return PageResult.From(result.Error!);
        string hint;
        if (state == "dropped") hint = "hint.thing_dropped"; else hint = "hint.thing_taken_back";
        return PageResult.Redirect("/things/" + id, hint);
    }
}

/// <summary>The question before a thing is deleted for good (its offers go too), and the delete itself. The delete cannot be undone, so it asks first (decision 485).</summary>
[Page("/things/{id:guid}/delete", "items.write", MaxBody = 4096)]
public sealed class ThingDeletePage(ReadThing read, DeleteThing delete) : Page
{
    private string _title = "";
    private Guid _id;

    public override async ValueTask Load(PageContext c)
    {
        _id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(read, _id);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _title = result.Value.Title;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(delete, c.RouteGuid("id") ?? Guid.Empty);
        return result.Ok ? PageResult.Redirect("/", "hint.thing_deleted") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page) =>
        page.Title("thing.delete_title").AddDialog(new Confirm("thing.delete_title", "thing.delete_text", "title", _title, "common.delete", $"/things/{_id}/delete", $"/things/{_id}") { IconName = Ic.Trash });
}
