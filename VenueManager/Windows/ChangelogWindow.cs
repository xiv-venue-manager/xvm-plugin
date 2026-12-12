using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using VenueManager.UI;

namespace VenueManager.Windows;

public class ChangelogWindow : Window, IDisposable
{
    private readonly record struct ChangelogEntry(string Version, string Date, string Tagline, bool IsCurrent, string[] Items);

#if DEV_FLAVOUR
    private static readonly ChangelogEntry[] Entries =
    [
        new("Dev build", "October 2026", "Direct link to the new system", IsCurrent: true,
        [
            "This is the test build. It only talks to the dev API and the dev website, never the live ones.",
            "Link with a one-time code from the dashboard (API Keys, Generate link code). The old API key is no longer used.",
            "Setup checklist in Settings, plus a Link current character button. Your own visits are not logged until your character is linked.",
            "Houses, apartments (main and subdivision) and FC houses are matched to your venues by address and saved automatically.",
            "Shift prompts: a Clock in button when a shift starts and Clock out when it runs past its end. Not now silences a shift. The status bar shows your shift at any venue.",
            "Rooms: reserve, release, lock, unlock and disable from the Rooms tab. Staff are blocked from locking and disabling, managers are not.",
            "New Bans tab. Ban alerts and patron tracking keep working with the Patrons tab hidden.",
            "Your own leave is now reported, and players already inside when you arrive are reported as present.",
        ]),

        new("Not working yet", "October 2026", "Known gaps", IsCurrent: false,
        [
            "Roles and the Inventory tab stay empty until the matching server update is on dev.",
            "The teleport button does not work for apartments, because Lifestream cannot be given an apartment address.",
            "Every chamber in an FC house counts as a different house, so chambers are not saved as venues.",
            "A patron who is still inside when the last staff member leaves stays shown as inside for a while.",
        ]),
    ];
#else
    private static readonly ChangelogEntry[] Entries =
    [
        new("v4.0.3", "December 2026", "Shift prompts for early and late seats", IsCurrent: true,
        [
            "Two seats of one position that overlap or touch, like an early and a late shift, now count as one shift. The shift ended prompt waits for the last one to end.",
            "Staff only see the services their roles are granted. Owners and managers still see all of them.",
        ]),

        new("v4.0.2", "December 2026", "My Shift fix for dotted time settings", IsCurrent: false,
        [
            "My Shift no longer stays empty on PCs whose regional settings write the time with dots, such as Finnish or Danish. The shift requests were being rejected by the server.",
        ]),

        new("Known limits", "November 2026", "Not working yet", IsCurrent: false,
        [
            "The teleport button does not work for apartments, because Lifestream cannot be given an apartment address.",
            "Every chamber in an FC house counts as a different house, so chambers are not saved as venues.",
            "A patron who is still inside when the last staff member leaves stays shown as inside for a while.",
        ]),

        new("v4.0.1", "November 2026", "A clearer Shifts tab, and a filter for services", IsCurrent: false,
        [
            "Open event shifts show the event they belong to, and the open board only lists shifts for your roles.",
            "Shifts are grouped by date, and your own shifts sit above the open ones on the Shifts tab.",
            "Your roles refresh with the shift poll, so a role change made on the dashboard shows up without reloading the plugin.",
            "A filter box on the Inventory tab and inside the Sales service dropdown. It matches the service name, the linked item and the category.",
            "Fixed the Link button leaving the rest of the window greyed out while a link was in progress.",
        ]),

        new("v4.0.0", "November 2026", "A new way to link, and shifts you can clock into", IsCurrent: false,
        [
            "The plugin now talks to the new XIV Venue Manager system. Link it with a one-time code from the dashboard (API Keys, Generate link code). Old API keys no longer work, so everyone needs to link again, once.",
            "Setup checklist at the top of Settings: link the account, link your current character, turn on XIV-App Sync. Your own visits are not logged until your character is linked.",
            "Link and unlink your characters from Settings with the Link current character button.",
            "Houses, apartments (main and subdivision) and FC houses are matched to your venues by address and saved automatically, and the plugin switches to the venue you are standing in.",
            "Shift prompts: a Clock in button 30 minutes before a scheduled shift and when it starts, and Clock out when it runs past its end. Not now silences a shift. The status bar shows your shift at any venue you work at.",
            "Join event shifts from the open board in the My Shift tab.",
            "Rooms: reserve, release, lock, unlock and disable from the Rooms tab. Staff cannot lock or disable, managers can.",
            "New Bans tab, always visible. Ban alerts and patron tracking keep working with the Patrons tab hidden.",
            "Your own leave is now reported, and players already inside when you arrive are reported as present.",
            "A visit is logged as staff only when your character is linked and you are clocked in at that venue. Otherwise it is logged as a patron visit.",
            "With Switch venue to match my shift on (the default), the plugin switches to the venue of a shift you are clocked in at and says so in chat. If you are clocked in at two venues it leaves the venue alone and warns you.",
            "A banned patron arriving prints a warning with the reason, even when chat alerts are snoozed or the Patrons tab is hidden. Turn it off with Ban Alerts in Settings. The banned list refreshes every 30 seconds.",
            "The Patrons Tab setting now only hides the tab and quiets arrival and leave alerts. Tracking and visit logging keep running.",
            "The API key and server URL fields are gone from Settings.",
            "Chat tells you when a sale or tip is logged without a live event, and when a venue conflict is found.",
            "Greeter Free Enable ignores your shift and venue.",
            "A failed event or rooms lookup now shows as a failure instead of looking like an empty list.",
        ]),

        new("v3.11.0", "August 2026", "Exterior Plot Tracking", IsCurrent: false,
        [
            "Patron tracking now works from the plot exterior, not just the house interior",
            "New Rooms tab for room status, new Inventory tab linking drinks to real FFXIV items",
            "VIP and ban badges added to the live guest list, refreshing automatically every 30s",
            "Fixed phantom patron detection in the garden — the exterior presence radius was a flat 50 yalms from you regardless of plot, letting passersby on the street or a neighboring lawn register as guests. Now a flat 15 yalms.",
            "Fixed exterior header staying on '(no venue)' for a venue saved before exterior tracking shipped, when approached from outside before ever going in",
            "Fixed chat sync messages firing in every house you walk into instead of just registered venues",
            "Sales dropdown and Inventory tab stock count now update immediately after a sale",
            "Promoted from testing (v3.10.0 – v3.10.10) to stable",
        ]),

        new("v3.9.2", "July 2026", "Tips & Venue Name Fix", IsCurrent: false,
        [
            "Added tip logging — a Sale/Tip toggle in the Sales tab, plus /xvm tip [amount] [customer] and /xvm tip! <amount> [customer] chat commands",
            "Fixed the main window header always showing '(no venue)' even while standing in a registered venue — the venue name was never actually being set",
        ]),

        new("v3.9.1", "July 2026", "Patron Tracking Fixes", IsCurrent: false,
        [
            "Fixed patron counts inflating after a plugin restart mid-event — the guest list restored from disk no longer sends a false 'leave' for people you're still standing next to",
            "Fixed duplicate entries when multiple staff plugins see the same patron arrive or leave — the server now checks the patron's actual last known state instead of a short time window",
            "Clarified the Patrons Tab warning: hiding it stops all patron logging to the XVM Website, not just chat notifications",
        ]),

        new("v3.9.0", "June 2026", "Lifestream Teleport", IsCurrent: false,
        [
            "Adds a teleport button to each venue row in the Venues tab",
            "Requires Lifestream; appears disabled with a tooltip if not installed",
            "Works across worlds and data centres where the game permits travel",
            "Note: venues saved before this update may show 'dev' as world name. Re-save them from inside the housing plot to fix.",
        ]),

        new("v3.8.4", "June 2026", "Greeter Safety Fix", IsCurrent: false,
        [
            "Auto-greeter now only fires at registered venues while a shift is active",
            "Prevents welcome tells from sending when visiting other players' houses",
        ]),

        new("v3.8.0 – v3.8.3", "May–June 2026", "Full UI Redesign", IsCurrent: false,
        [
            "Complete visual overhaul — XIV blue design system matching xivvenuemanager.com",
            "Icon sidebar navigation replaces horizontal tab bar",
            "Dark navy background (#070b14), XIV blue (#00b4ff) primary accent",
            "Primary action buttons (Log Sale, Clock In/Out) highlighted in XIV blue",
            "Styled section headers, gate messages, and empty states throughout",
            "Compact spacing and card-feel child regions with subtle borders",
            "Default window size set to 480×580, minimum 320×400",
        ]),

        new("v3.7.5 – v3.7.6", "May 2026", "Auto-Greeter & Dalamud Review Fixes", IsCurrent: false,
        [
            "Re-entry greeter with independent message and toggle",
            "Auto-greeter fires via /tell independently of chat alert settings",
            "Dalamud review pass — all F-01 through F-10 findings resolved",
            "CI: Discord release ping to #announcements on publish",
        ]),

        new("v3.7.0 – v3.7.4", "May 2026", "Auto-Greeter", IsCurrent: false,
        [
            "Auto-greeter: automatically send /tell to patrons on venue entry",
            "Greet on first entry only, configurable message per venue",
            "Fixed command routing to use ProcessChatBoxEntry for /tell dispatch",
        ]),

        new("v3.6.7 – v3.6.9", "May 2026", "Sounds & Onboarding", IsCurrent: false,
        [
            "New sound options: Booba and Hello MF doorbells",
            "First-run onboarding banner with setup instructions",
            "HomeWorld fallback fix for cross-world patrons",
            "Slash commands renamed: /venue → /xvenue, /vm → /xvm",
        ]),

        new("v3.6.4 – v3.6.6", "April 2026", "Sales & Patron Improvements", IsCurrent: false,
        [
            "Sato doorbell sound option for patron entries",
            "Session sales tally displayed in dashboard strip",
            "Patron sync reliability improvements",
        ]),
    ];
#endif

    public ChangelogWindow() : base(
#if DEV_FLAVOUR
        "XIV Venue Manager (Dev) — Changelog###XIVVMChangelog",
#else
        "XIV Venue Manager — Changelog###XIVVMChangelog",
#endif
        ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse)
    {
        Size          = new Vector2(540, 620);
        SizeCondition = ImGuiCond.Always;
    }

    public void Dispose() { }

    public override void PreDraw()
    {
        ImGui.SetNextWindowPos(
            new Vector2(
                (ImGui.GetIO().DisplaySize.X - Size!.Value.X) * 0.5f,
                (ImGui.GetIO().DisplaySize.Y - Size!.Value.Y) * 0.5f),
            ImGuiCond.Appearing);
        base.PreDraw();
    }

    public override void Draw()
    {
        using var theme = ThemeManager.Scope();

        // Header
        ImGui.TextColored(Colors.XivBlue, "XIV Venue Manager");
        ImGui.SameLine();
        ImGui.TextColored(Colors.XivOverlay0, $"  Changelog");
        ImGui.Separator();
        ImGui.Spacing();

        // Changelog entries
        float listH = Size!.Value.Y - 110f;
        ImGui.BeginChild("##changelog_list", new Vector2(-1, listH), false);

        foreach (var entry in Entries)
        {
            drawEntry(entry);
            ImGui.Spacing();
        }

        ImGui.EndChild();

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        // Footer buttons
        float btnW = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X * 2) / 3f;

        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.00f, 0.45f, 0.35f, 0.85f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.00f, 0.60f, 0.47f, 1.00f));
        if (ImGui.Button("Ko-fi", new Vector2(btnW, 0)))
            Process.Start(new ProcessStartInfo { FileName = "https://ko-fi.com/ehnocure", UseShellExecute = true });
        ImGui.PopStyleColor(2);

        ImGui.SameLine();

        ImGui.PushStyleColor(ImGuiCol.Button,        new Vector4(0.05f, 0.25f, 0.45f, 0.85f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.00f, 0.45f, 0.70f, 1.00f));
        if (ImGui.Button("GitHub", new Vector2(btnW, 0)))
            Process.Start(new ProcessStartInfo { FileName = "https://github.com/BluntEXE/XIVVenueManagerSync", UseShellExecute = true });
        ImGui.PopStyleColor(2);

        ImGui.SameLine();

        using (ThemeManager.PrimaryButton())
        {
            if (ImGui.Button("Close", new Vector2(btnW, 0)))
                IsOpen = false;
        }
    }

    private static void drawEntry(ChangelogEntry entry)
    {
        var titleColor  = entry.IsCurrent ? Colors.XivBlue    : Colors.XivSubtext0;
        var tagColor    = entry.IsCurrent ? Colors.XivText     : Colors.XivOverlay0;
        var flags = entry.IsCurrent
            ? ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.Framed
            : ImGuiTreeNodeFlags.Framed;

        ImGui.PushStyleColor(ImGuiCol.Text,   titleColor);
        ImGui.PushStyleColor(ImGuiCol.Header, entry.IsCurrent
            ? new Vector4(Colors.XivSurface1.X, Colors.XivSurface1.Y, Colors.XivSurface1.Z, 0.6f)
            : new Vector4(Colors.XivSurface0.X, Colors.XivSurface0.Y, Colors.XivSurface0.Z, 0.4f));

        bool open = ImGui.CollapsingHeader($" {entry.Version}  –  {entry.Date}###{entry.Version}", flags);

        ImGui.PopStyleColor(2);

        ImGui.SameLine();
        ImGui.TextColored(tagColor, $"  {entry.Tagline}");

        if (!open) return;

        ImGui.Indent(12f);
        ImGui.Spacing();
        foreach (var item in entry.Items)
        {
            ImGui.Bullet();
            ImGui.SameLine();
            ImGui.TextWrapped(item);
        }
        ImGui.Spacing();
        ImGui.Unindent(12f);
    }
}
