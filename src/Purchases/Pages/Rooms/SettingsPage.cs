using Base.Service;
using Base.Web.Pages;
using Base.Ui;
using Base.Web.Settings;

namespace Purchases.Rooms;

/// <summary>The settings of the app: the base's areas (look, account, installation) as a list, and the rooms of the household. Any signed-in person may open it.</summary>
[Page("/settings", Permissions.Session, MaxBody = 4096)]
public sealed class SettingsPage : Page
{
    public override ValueTask Load(PageContext c) => ValueTask.CompletedTask;

    public override void Define(PageBody page)
    {
        page.Title("settings.title").Layout("narrow stack");
        page.Add(new SettingsAreas());
    }
}
