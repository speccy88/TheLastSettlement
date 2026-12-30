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
        None, Tips, Wheel, Build, Pause, Person, Team, Bell, Detail, Map, Options, Trade, Inventory, Help, Restart, Winch, Skip, Plans, Party
    }
    Page menu;
    Intent input;
    Vector2 origin, scale;
    Buttons previous;
    bool lockAction, planned, trigger, mouseBuild, mouseTracked, bufferedHit;
    int wheel, sel, repeat, cursor, lastBuilt = -1, oldX = -1, oldY = -1;
    Kind tool;
    Worker who; Site site;
    int targetIndex;
    bool thumbDown;
    Choice Current => v.Focus(targetIndex);
    readonly ControlInput thumb = ControlInput.OfController("R3");
    readonly List<(Rectangle box, Action run)> buttons = [];
    readonly ControlInput rt = ControlInput.OfController("R2");
    readonly ControlInput lt = ControlInput.OfController("L2");
    readonly Keys[] shortcuts = [Keys.C, Keys.Space, Keys.N, Keys.K, Keys.I, Keys.G, Keys.H, Keys.R, Keys.T, Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6];
    readonly HashSet<Keys> keys = [];
    string Bind(Buttons k) => $"{Game.Controls.Keyboard(k)} / {Game.Controls.Controller(k)}";
    string ActionKey => Bind(Buttons.A);
    string AttackKey => Bind(Buttons.B);
    bool Frozen => planned || menu is not (Page.None or Page.Build or Page.Wheel);
    void Show(Page page)
    {
        if (trace)
            Log($"Écran {page}");
        menu = page;
        sel = repeat = targetIndex = 0;
        input = default;
        bufferedHit = false;
        lockAction = true;
        mouseBuild = false;
        buttons.Clear();
        if (page is Page.None or Page.Build)
            lastBuilt = -1;
    }
    void Back()
    {
        if (menu == Page.Person)
        {
            Show(Page.Team);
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
            v.Say("Construction en extérieur");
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
    string Reason => cursor != Limit(cursor) ? "Approchez-vous de la rive" : v.Refusal(tool, cursor);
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
        if (trace)
            Log($"Plan {tool} {X(cursor)},{Y(cursor)}");
        if (b != null && tool is not (Kind.Wall or Kind.RockWall))
            Show(Page.None);
    }
    void Interact()
    {
        if (H.Down > 0)
            return;
        if (H.Work != Work.None)
        {
            v.Stop();
            return;
        }
        var c = Current;
        targetIndex = 0;
        if (c.Type == Target.Worker)
        {
            who = S.People.Find(a => a.Id == c.Id);
            if (who != null)
                Show(Page.Person);
        }
        else if (c.Type == Target.Site && c.Id != 0)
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
        previous = held;
        if (trace && pressed != Buttons.None)
            Log($"Entrée F{e.Frame} {pressed} {menu}");
        bool fire = (held & Buttons.B) != 0, ok = (held & Buttons.A) != 0;
        bool tr = Game.Controls.IsHeld(rt);
        bool open = tr && !trigger || (pressed & Buttons.R) != 0;
        trigger = tr;
        bool guard = Game.Controls.IsHeld(lt) || (held & (Buttons.Y)) != 0;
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
        if (!move)
            repeat = 0;
        bool step = move && (++repeat == 1 || repeat >= 15 && repeat % 5 == 0 || (pressed & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) != 0);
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
        if (!fire && !ok && !m.Left.IsHeld && !m.Right.IsHeld)
            lockAction = false;
        bool enter = (pressed & Buttons.A) != 0 && !lockAction;
        input = default;
        if (left && !lockAction)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
                if (buttons[i].box.Contains(x, y))
                {
                    buttons[i].run();
                    return;
                }
        }
        if (S.Result != Result.Running && menu != Page.Restart)
        {
            Navigate(step, dx, dy, enter);
            return;
        }
        if (key == Keys.K)
        {
            Save();
            v.Say("Partie sauvegardée");
            return;
        }
        if (key == Keys.Space && menu is Page.None or Page.Wheel or Page.Build)
        {
            planned = !planned;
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
        if ((pressed & (Buttons.X | Buttons.Select)) != 0 || key == Keys.I)
        {
            Show(menu == Page.Inventory ? Page.None : Page.Inventory);
            return;
        }
        if (key == Keys.H)
        {
            Show(menu == Page.Help ? Page.None : Page.Help);
            return;
        }
        if (key == Keys.G)
        {
            Show(menu == Page.Map ? Page.None : Page.Map);
            return;
        }
        if (key == Keys.R)
        {
            Show(menu == Page.Bell ? Page.None : Page.Bell);
            return;
        }
        if (key == Keys.N && v.Phase == Phase.Day)
        {
            Show(Page.Skip);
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
                if (inside && (moved || left))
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
        bool thumbHeld = Game.Controls.IsHeld(thumb);
        bool change = thumbHeld && !thumbDown || key == Keys.T || inside && m.Wheel != 0;
        thumbDown = thumbHeld;
        if (move)
            targetIndex = 0;
        if (change && H.Work == Work.None && H.Down == 0)
        {
            targetIndex++;
            var target = Current;
            if (target.Type == Target.None)
                targetIndex = 0;
            else
                v.Say("Cible • " + target.Label, 1);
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
            if (Sq(wx - H.X, wy - H.Y) < 42 * 42)
            {
                if (targetIndex == 0)
                    H.Dir = Valley.Facing(wx - H.X, wy - H.Y);
                // Sur le sol libre, le clic sert à marcher même à moins de trois cases.
                if (H.Work != Work.None || Current.Type != Target.None)
                {
                    Interact();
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
        var entries = MenuItems();
        if (entries.Count == 0)
            return;
        if (step)
            sel = (sel + (dy != 0 ? dy : dx) + entries.Count) % entries.Count;
        if (enter)
            entries[sel % entries.Count].act();
    }
}
