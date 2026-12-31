using Triforge.Api;
using Microsoft.Xna.Framework;
using Keys = Microsoft.Xna.Framework.Input.Keys;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement;
public sealed partial class TheLastSettlementMod
{
    enum Page
    {
        None, Tips, Wheel, Build, Pause, Person, Team, Bell, Detail, Map, Options, Trade, Inventory, Help, Restart, Winch, Skip, Plans, Party, Retry, Post, Layout
    }
    Page menu;
    readonly List<(Page page, int index)> parents = [];
    readonly List<(Rectangle box, int index)> choices = [];
    bool waitForNeutral;
    const Buttons Directions = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right;
    Intent input;
    Vector2 origin, scale;
    Buttons previous;
    bool lockAction, planned, trigger, mouseBuild, mouseTracked, bufferedHit;
    int wheel, sel, repeat, cursor, lastBuilt = -1, oldX = -1, oldY = -1;
    Kind tool;
    Worker who; Site site;
    int targetIndex;
    Choice Current
    {
        get
        {
            if (device == Device.Mouse && mouseTracked && view.Zoom > 0 && targetIndex == 0)
            {
                var pointed = v.Focus(pointerX: view.Ox + oldX / view.Zoom, pointerY: view.Oy + oldY / view.Zoom);
                if (pointed.Type != Target.None)
                    return pointed;
            }
            return v.Focus(targetIndex);
        }
    }
    readonly List<(Rectangle box, Action run)> buttons = [];
    readonly ControlInput rt = ControlInput.OfController("R2");
    readonly ControlInput lt = ControlInput.OfController("L2");
    readonly Keys[] shortcuts = [Keys.C, Keys.Space, Keys.N, Keys.K, Keys.I, Keys.G, Keys.H, Keys.R, Keys.T, Keys.U, Keys.J, Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6];
    readonly HashSet<Keys> keys = [];
    enum Device
    {
        Keys, Pad, Mouse
    }
    Device device;
    void DetectDevice(Buttons pressed)
    {
        if (pressed == Buttons.None)
            return;
        foreach (var b in Game.Controls.All)
        {
            if ((pressed & b) == 0)
                continue;
            if (Game.Controls.Keyboard(b) is { } key && Game.Controls.IsHeld(key))
                device = Device.Keys;
            else if (Game.Controls.Controller(b) is { } pad && Game.Controls.IsHeld(pad))
                device = Device.Pad;
        }
    }
    string Bind(Buttons k)
    {
        string key = Game.Controls.Keyboard(k)?.Name;
        string pad = Game.Controls.Controller(k)?.Name;
        return (device == Device.Pad ? pad ?? key : key ?? pad) ?? "—";
    }
    string Controls(string key, string pad) => device == Device.Pad ? pad : key;
    string BuildKey => Controls("C", Game.Controls.Controller(Buttons.R)?.Name ?? "RT");
    string MapKey => Controls("G", Game.Controls.Controller(Buttons.L)?.Name ?? "LB");
    string ActionKey => device == Device.Mouse ? L("Clic gauche", "Left click") : Bind(Buttons.A);
    string AttackKey => device == Device.Mouse ? L("Clic droit", "Right click") : Bind(Buttons.B);
    string ShieldKey => device == Device.Mouse ? L("Milieu", "Middle") : Bind(Buttons.Y);
    string PlanKey => Controls(L("Espace", "Space"), Game.Controls.Controller(Buttons.Select)?.Name ?? "Back");
    string NextKey => device == Device.Mouse ? L("Molette", "Scroll") : Controls("T", Bind(Buttons.Y) + " + " + Bind(Buttons.R));
    void TogglePlan()
    {
        planned = !planned;
        bufferedHit = false;
        H.QueuedStrike = 0;
        input = default;
        mouseBuild = false;
        lockAction = true;
        Sound("page", false);
        if (trace)
            Log($"Planification {planned} • {S.Tick}");
    }
    bool PanelActive => S.Result != Result.Running || menu is not (Page.None or Page.Build or Page.Wheel);
    bool Frozen => (planned || PanelActive) && !LettingPass;
    void Show(Page page)
    {
        // Shortcuts can jump between panels. Revisit the existing page instead
        // of growing a loop between e.g. Guide, Tips and the roster.
        if (page is Page.None or Page.Pause or Page.Wheel or Page.Build)
            parents.Clear();
        else if (menu != Page.None && menu != page && S.Result == Result.Running)
        {
            int existing = parents.FindIndex(p => p.page == page);
            if (existing >= 0)
            {
                GoBackTo(existing);
                return;
            }
            parents.Add((menu, sel));
        }
        OpenPage(page);
    }
    void OpenPage(Page page)
    {
        stillScene = false;
        if (playing && menu != page && S.Result == Result.Running)
            Sound("page", false);
        if (trace)
            Log($"Écran {page}");
        menu = page;
        sel = repeat = targetIndex = 0;
        if (page == Page.Map)
        {
            sel = Math.Max(0, pin);
            chart = null;
        }
        input = default;
        bufferedHit = false;
        if (page != Page.None)
            H.QueuedStrike = 0;
        lockAction = true;
        mouseBuild = false;
        waitForNeutral = page != Page.None && (previous & Directions) != 0;
        buttons.Clear();
        choices.Clear();
        if (page is Page.None or Page.Build)
            lastBuilt = -1;
    }
    void GoBackTo(int index)
    {
        var parent = parents[index];
        parents.RemoveRange(index, parents.Count - index);
        OpenPage(parent.page);
        sel = parent.index;
    }
    void Toggle(Page page)
    {
        if (page == menu)
            Back();
        else
            Show(page);
    }
    void Back()
    {
        if (parents.Count > 0)
        {
            GoBackTo(parents.Count - 1);
            return;
        }
        if (menu == Page.Build)
        {
            Show(Page.Wheel);
            return;
        }
        if (menu == Page.None && planned)
        {
            planned = false;
            return;
        }
        Show(Page.None);
    }
    int Hover(int x, int y, int current)
    {
        for (int i = choices.Count - 1; i >= 0; --i)
            if (choices[i].box.Contains(x, y))
                return choices[i].index;
        return current;
    }
    void Pick(int n)
    {
        if (n == 8)
        {
            Show(Page.Plans);
            return;
        }
        if (n == 6)
        {
            Show(Page.Team);
            return;
        }
        if (n == 7)
        {
            Show(Page.Bell);
            return;
        }
        if (H.Room != Place.Valley)
        {
            v.Say(L("Construction en extérieur", "Build outdoors"));
            Back();
            return;
        }
        tool = (Kind)n;
        int dx = H.Dir == 1 ? -1 : H.Dir == 3 ? 1 : 0, dy = H.Dir == 0 ? 1 : H.Dir == 2 ? -1 : 0;
        cursor = Plan.Id(Math.Clamp(X(H.Tile) + dx * 2, 1, 62), Math.Clamp(Y(H.Tile) + dy * 2, 1, 62));
        if (tool == Kind.Bridge)
            cursor = Bridge;
        if (n < 6)
            wheel = n;
        Show(Page.Build);
    }
    int Limit(int point)
    {
        int x = Math.Clamp(X(point), Math.Max(0, X(H.Tile) - 10), Math.Min(63, X(H.Tile) + 10));
        int y = Math.Clamp(Y(point), Math.Max(0, Y(H.Tile) - 8), Math.Min(63, Y(H.Tile) + 8));
        return Plan.Id(x, y);
    }
    string Reason => cursor != Limit(cursor) ? L("Approchez-vous de la rive", "Move closer to the riverbank") : v.Refusal(tool, cursor);
    void PlaceWork()
    {
        if (cursor < 0 || cursor == lastBuilt)
            return;
        lastBuilt = cursor;
        string why = Reason;
        if (why != "")
        {
            v.Say(why, 2);
            return;
        }
        var b = v.PlanSite(tool, cursor);
        if (b != null)
            history.Push(b);
        if (trace)
            Log($"Plan {tool} {X(cursor)},{Y(cursor)}");
        if (b != null && tool is not (Kind.Wall or Kind.RockWall))
            Show(Page.None);
    }
    void Interact(Choice? pointed = null)
    {
        if (H.Down > 0)
            return;
        if (H.Work != Work.None)
        {
            v.Stop();
            return;
        }
        var c = pointed ?? Current;
        targetIndex = 0;
        if (c.Type == Target.Worker)
        {
            who = S.People.Find(a => a.Id == c.Id);
            if (who != null)
                Show(Page.Person);
        }
        else if (c.Type == Target.Site && c.Id == 0)
        {
            // The bank shortcut goes through the same cost, confirmation and
            // undo path as the drawbridge in the wheel.
            Pick((int)Kind.Bridge);
        }
        else if (c.Type == Target.Site)
        {
            site = v.Sites[c.Tile];
            if (site == null)
                return;
            if (site.Ruin)
            {
                v.Use(c);
                return;
            }
            if (site.Kind == Kind.Bridge && site.Live)
            {
                if (S.Raised || S.Closing)
                {
                    v.Winch();
                    return;
                }
                Show(Page.Winch);
                return;
            }
            Show(Page.Detail);
        }
        else if (c.Type == Target.Point && (Special)c.Id == Special.Market)
            Show(Page.Trade);
        else if (c.Type == Target.Point && (Special)c.Id == Special.Hatch && S.Day == 30 && !S.Sealed)
        {
            if (S.Expedition)
                v.Depart();
            else
                Show(Page.Party);
        }
        else
            v.Use(c);
    }
    void Input(InputArgs e)
    {
        if (!playing || !Game.World.IsPlaying || view == null)
            return;
        var held = e.Held;
        e.Held = Buttons.None;
        var pressed = held & ~previous;
        DetectDevice(pressed);
        previous = held;
        if (trace && pressed != Buttons.None)
            Log($"Entrée F{e.Frame} {pressed} {menu}");
        bool fire = (held & Buttons.B) != 0, ok = (held & Buttons.A) != 0;
        bool tr = Game.Controls.IsHeld(rt);
        bool open = tr && !trigger || (pressed & Buttons.R) != 0;
        trigger = tr;
        bool guard = Game.Controls.IsHeld(lt) || (held & Buttons.Y) != 0;
        // The stick clicks are reserved for the Triforge menu and bug log.
        bool cycle = guard && (pressed & Buttons.R) != 0 && menu == Page.None;
        if (cycle)
            open = false;
        if (tr || Game.Controls.IsHeld(lt))
            device = Device.Pad;
        var m = Game.Mouse;
        int x = (int)MathF.Round(origin.X + m.PictureX * scale.X), y = (int)MathF.Round(origin.Y + m.PictureY * scale.Y);
        // Le premier dessin initialise le repère. Il ne doit pas déplacer le viseur de la manette.
        bool inside = m.IsOver && scale.X > 0, moved = mouseTracked && (x != oldX || y != oldY);
        mouseTracked = inside;
        bool left = inside && m.Left.IsPressed, right = inside && m.Right.IsPressed;
        oldX = x;
        oldY = y;
        int dx = ((held & Buttons.Right) != 0 ? 1 : 0) - ((held & Buttons.Left) != 0 ? 1 : 0);
        int dy = ((held & Buttons.Down) != 0 ? 1 : 0) - ((held & Buttons.Up) != 0 ? 1 : 0);
        bool move = (dx != 0 || dy != 0);
        if (!move || (pressed & Directions) != 0)
            waitForNeutral = false;
        if (waitForNeutral)
            move = false;
        if (!move)
            repeat = 0;
        bool step = move && (++repeat == 1 || repeat >= 15 && repeat % 5 == 0 || (pressed & Directions) != 0);
        Keys key = Keys.None;
        foreach (var k in shortcuts)
        {
            if (Game.Controls.IsHeld(ControlInput.OfKey(k)))
            {
                if (keys.Add(k))
                    key = k;
            }
            else
                keys.Remove(k);
        }
        if (key != Keys.None)
            device = Device.Keys;
        else if (left || right || inside && (m.Middle.IsPressed || m.Wheel != 0 || moved && !move && !fire && !guard))
            device = Device.Mouse;
        if (!fire && !ok && !m.Left.IsHeld && !m.Right.IsHeld)
            lockAction = false;
        bool enter = (pressed & Buttons.A) != 0 && !lockAction;
        input = default;
        if (inside && (moved || left) && !move)
            sel = Hover(x, y, sel);
        if (inside && m.Wheel != 0 && !move && choices.Count != 0)
        {
            step = true;
            dy = -Math.Sign(m.Wheel);
        }
        if (left && !lockAction)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
                if (buttons[i].box.Contains(x, y))
                {
                    lockAction = true;
                    buttons[i].run();
                    return;
                }
        }
        if (S.Result != Result.Running)
        {
            if (menu is Page.Restart or Page.Retry && ((pressed & Buttons.B) != 0 || right))
            {
                Back();
                return;
            }
            Navigate(step, dx, dy, enter);
            return;
        }
        if (key == Keys.K)
        {
            Save();
            v.Say(L("Partie sauvegardée", "Game saved"));
            return;
        }
        if (menu == Page.Layout)
        {
            if (key == Keys.U || (pressed & Buttons.Y) != 0)
                UndoExample();
            else if ((pressed & Buttons.B) != 0 || right)
                Back();
            else if ((pressed & Buttons.Start) != 0)
                FinishExample();
            else
                Navigate(step, dx, dy, enter);
            return;
        }
        if (menu == Page.Wheel && FirstDay && (key == Keys.H || (pressed & Buttons.X) != 0))
        {
            Show(Page.Tips);
            return;
        }
        if (((pressed & Buttons.Select) != 0 || key == Keys.Space) && menu is Page.None or Page.Wheel or Page.Build)
        {
            TogglePlan();
            return;
        }
        if ((pressed & Buttons.Start) != 0)
        {
            if (planned && menu is Page.None or Page.Build or Page.Wheel)
            {
                planned = false;
                Show(Page.None);
            }
            else
                Show(menu == Page.Pause ? Page.None : Page.Pause);
            return;
        }
        if ((pressed & Buttons.X) != 0 || key == Keys.I)
        {
            Toggle(Page.Inventory);
            return;
        }
        if (key == Keys.H)
        {
            Toggle(Page.Help);
            return;
        }
        if (key == Keys.G || (pressed & Buttons.L) != 0 && key != Keys.C)
        {
            Toggle(Page.Map);
            return;
        }
        if (key == Keys.J)
        {
            Toggle(Page.Team);
            return;
        }
        if (menu is Page.Wheel or Page.Build &&
            (key == Keys.U || (menu == Page.Build || !S.Campaign) && (pressed & Buttons.Y) != 0))
        {
            Undo();
            return;
        }
        if (key == Keys.R)
        {
            Toggle(Page.Bell);
            return;
        }
        if (key == Keys.N && v.Phase == Phase.Day)
        {
            Toggle(Page.Skip);
            return;
        }
        if (open || key == Keys.C)
        {
            Show(menu is Page.Wheel or Page.Build ? Page.None : Page.Wheel);
            return;
        }
        if (menu is Page.None or Page.Wheel or Page.Build && key >= Keys.D1 && key <= Keys.D6)
        {
            Pick(key - Keys.D1);
            return;
        }
        if (menu != Page.None)
        {
            if ((pressed & Buttons.B) != 0 || right)
            {
                Back();
                return;
            }
            if (menu == Page.Wheel)
            {
                if (S.Campaign && (pressed & Buttons.Y) != 0)
                {
                    Show(Page.Plans);
                    return;
                }
                if (move)
                    wheel = (int)Math.Round(Math.Atan2(dx, -dy) * 4 / Math.PI + 8) % 8;
                if (inside && moved && !move)
                    for (int i = 0; i < 8; i++)
                    {
                        var (cx, cy) = Spoke(i);
                        if (Rect(cx - 78, cy - 48, 156, 96).Contains(x, y))
                            wheel = i;
                    }
                if (inside && m.Wheel != 0)
                    wheel = (wheel + 8 - Math.Sign(m.Wheel)) % 8;
                if (enter)
                    Pick(wheel);
                return;
            }
            if (menu == Page.Build)
            {
                if (step)
                {
                    cursor = Limit(Plan.Id(Math.Clamp(X(cursor) + dx, 0, 63), Math.Clamp(Y(cursor) + dy, 0, 63)));
                    if (trace)
                        Log($"Curseur {X(cursor)},{Y(cursor)}");
                }
                bool overButton = false;
                if (inside && moved)
                    foreach (var button in buttons)
                        overButton |= button.box.Contains(x, y);
                if (inside && !overButton && (moved || left))
                {
                    int q = At(view.Ox + x / view.Zoom, view.Oy + y / view.Zoom);
                    if (q >= 0)
                        cursor = Limit(q);
                }
                if (left && !lockAction)
                    mouseBuild = true;
                if (!m.Left.IsHeld)
                    mouseBuild = false;
                if (!ok && !mouseBuild)
                    lastBuilt = -1;
                if (enter || left && !lockAction || !lockAction && (tool == Kind.Wall || tool == Kind.RockWall) && (ok || mouseBuild))
                    PlaceWork();
                return;
            }
            Navigate(step, dx, dy, enter);
            return;
        }
        bool change = cycle || key == Keys.T || inside && m.Wheel != 0;
        if (move)
            targetIndex = 0;
        if (change && H.Work == Work.None && H.Down == 0)
        {
            targetIndex++;
            var target = Current;
            if (!target.Multiple)
                targetIndex = 0;
            else
                v.Say(L("Cible • ", "Target • ") + target.Label, 1);
            if (trace)
                Log($"Sélection {targetIndex} • {target.Type} {target.Id}");
            input = new(dx, dy, Shield: guard);
            return;
        }
        if (enter)
        {
            Interact();
            return;
        }
        if (left && !lockAction)
        {
            int wx = view.Ox + x / view.Zoom, wy = view.Oy + y / view.Zoom;
            if (Sq(wx - H.X, wy - H.Y) < 62 * 62)
            {
                if (targetIndex == 0)
                    H.Dir = Valley.Facing(wx - H.X, wy - H.Y);
                // Sur le sol libre, le clic sert à marcher même à moins de trois cases.
                var hit = v.Focus(pointerX: wx, pointerY: wy);
                if (H.Work != Work.None || hit.Type != Target.None)
                {
                    Interact(hit);
                    lockAction = true;
                    return;
                }
            }
        }
        if (inside && m.Left.IsHeld && !lockAction)
        {
            int sx = view.Ox + x / view.Zoom - H.X, sy = view.Oy + y / view.Zoom - H.Y;
            dx = Math.Abs(sx) > 5 ? Math.Sign(sx) : 0;
            dy = Math.Abs(sy) > 5 ? Math.Sign(sy) : 0;
        }
        // Même une pression de moins de deux images déclenche un seul coup.
        if (!lockAction && !planned && (right || (pressed & Buttons.B) != 0))
            bufferedHit = true;
        input = new(dx, dy, !lockAction && (fire || m.Right.IsHeld && inside), guard || m.Middle.IsHeld && inside);
    }
    void Navigate(bool step, int dx, int dy, bool enter)
    {
        if (!step && !enter)
            return;
        var entries = MenuItems();
        if (entries.Count == 0)
            return;
        if (menu == Page.Options && step && dy == 0 && dx != 0 && sel < entries.Count - 1)
        {
            ChangeOption(sel, dx);
            return;
        }
        if (step && entries.Count > 1)
        {
            sel = (sel + (dy != 0 ? dy : dx) + entries.Count) % entries.Count;
            Sound("page", false);
        }
        if (enter)
            entries[sel % entries.Count].act();
    }
}
