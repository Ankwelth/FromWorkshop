// Expanse Signs
// =====================================
// Version: 1.3.0
// Date: 2026-12-01
//
// Turns any LCD (or a screen on a cockpit / programmable block) into an Expanse style sign.
//
// Setup
//   1. Put this script in a programmable block and run it.
//   2. Add [Sign] to the name of an LCD. The script writes a template into its Custom Data.
//   3. Edit the Custom Data, or paste one of the ready-made signs from Signs.txt over it.
//      The sign updates within a few seconds. No need to touch the script.
//
// Custom Data of each sign:
//   [Sign]
//   Title=SECURITY          big gold text
//   Subtitle=ADMIN          smaller text under the rule (leave empty for none)
//   Accent=Gold             Gold, Amber, Cyan, Mint, Red or Orange (colour of the title and brackets)
//   Arrow=None              None, Left, Right, Up or Down (adds a direction arrow, handy for corridors)
//   Surface=0               which screen on a cockpit / programmable block (LCD panels ignore this)
//   Scan=true               faint scan line slowly moving down the sign
//   Boot=true               play the boot-up sequence on this sign
//   Flicker=None            None, Light or Heavy: random bursts of flickering, like a failing panel
//
// Run arguments (optional):
//   refresh  - rescan blocks and reload Custom Data right now
//   reset    - blank every sign and let go of the screens
//   boot     - replay the boot-up sequence on every sign
//
// Boot-up: the programmable block's own screen and every sign play a short Expanse boot-up sequence when the script starts, after a power loss
// and with the "boot" argument, then settles on its sign. Add Boot=false to a sign's Custom Data to skip it there.
//
// Options for the script itself (tag, boot-up, ScreenTitle) are in the Custom Data of the programmable block.
// The block's own screen boots and then settles on JK-OS // KANE TELEMETRY (not used if you tag the block itself as a sign).

const string Version = "1.3.0";
const string cfgSection = "ExpanseSigns";
const string signSection = "Sign";

string signTag = "[Sign]";
bool bootEnabled = true;
double bootSeconds = 4;
Random rnd = new Random();
float dim = 1f;
const string bootBrand = "JK-OS // KANE TELEMETRY";
static readonly string[] bootLabels = { "DISPLAY DRIVER", "PANEL POWER", "CUSTOM DATA", "SIGNAL LINK", "ACCENT LAMP", "SCAN MODULE", "TIME SYNC", "LINK HANDSHAKE" };

static readonly Color cPanel = new Color(14, 28, 38);
static readonly Color cGold = new Color(255, 196, 40);
static readonly Color cAmber = new Color(232, 150, 30);
static readonly Color cAmberDim = new Color(120, 80, 20);
static readonly Color cCyan = new Color(30, 225, 245);
static readonly Color cMint = new Color(70, 245, 170);
static readonly Color cRed = new Color(255, 70, 50);
static readonly Color cOrange = new Color(255, 110, 35);
static readonly Color cValue = new Color(235, 245, 250);
static readonly Color cTrack = new Color(20, 40, 52);

class Sign
{
    public IMyTerminalBlock Block;
    public IMyTextSurface Surface;
    public string Title = "";
    public string Subtitle = "";
    public Color Accent;
    public string Arrow = "none";
    public bool Scan = true;
    public string LastData = null;
    public bool ModeSet = false;
    public bool Valid = true;
    public bool Boot = true;
    public int Flicker = 0;
    public bool Flickering = false;
    public double NextFlicker = 0;
    public double FlickerEnd = 0;
    public bool Booting = false;
    public double BootStart = 0;
    public double LastDraw = -1;
}

List<Sign> signs = new List<Sign>();
List<IMyTerminalBlock> found = new List<IMyTerminalBlock>();
Dictionary<long, Sign> byId = new Dictionary<long, Sign>();
MyIni ini = new MyIni();
double clock = 0;
double sinceScan = 999;
int frame = 0;
bool stopped = false;

public Program()
{
    LoadOwnConfig();
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    Rescan();
    StartBoot();
    BtStart();
}

public void Main(string argument, UpdateType updateType)
{
    double dt = Math.Max(Runtime.TimeSinceLastRun.TotalSeconds, 0);
    clock += dt;
    sinceScan += dt;
    BtUpdate();

    string arg = (argument ?? "").Trim().ToLower();
    if (arg == "refresh")
    {
        stopped = false;
        LoadOwnConfig();
        Rescan();
    }
    else if (arg == "boot")
    {
        stopped = false;
        StartBoot();
        BtStart();
    }
    else if (arg == "reset")
    {
        ReleaseAll();
        stopped = true;
    }

    // A long gap between two runs means the block had no power: replay the boot-up
    if (dt > 2.0 && !stopped)
        StartBoot();

    if (stopped)
    {
        Echo("Expanse Signs " + Version + "\nStopped. Run 'refresh' to start again.");
        return;
    }

    if (sinceScan > 10.0)
        Rescan();

    bool anyBooting = false;
    foreach (Sign s in signs)
    {
        try
        {
            UpdateFlicker(s);
            double wait = (s.Booting || s.Flickering) ? 0.05 : 0.2;
            if (s.LastDraw >= 0 && clock - s.LastDraw < wait)
            {
                anyBooting |= s.Booting || s.Flickering;
                continue;
            }
            s.LastDraw = clock;
            Draw(s);
            anyBooting |= s.Booting || s.Flickering;
        }
        catch (Exception)
        {
            // one bad screen never stops the others
        }
    }

    anyBooting |= btBooting;

    // Smooth animation only while something is booting
    UpdateFrequency wanted = anyBooting ? UpdateFrequency.Update1 : UpdateFrequency.Update10;
    if (Runtime.UpdateFrequency != wanted)
        Runtime.UpdateFrequency = wanted;

    Echo("Expanse Signs " + Version + "\nTag: " + signTag + "\nSigns: " + signs.Count);
}

// Flicker comes in random bursts: a quiet gap, then a short burst where the brightness jumps about
void UpdateFlicker(Sign s)
{
    if (s.Flicker <= 0 || s.Booting)
    {
        s.Flickering = false;
        return;
    }

    if (s.NextFlicker == 0)
        s.NextFlicker = clock + 1 + rnd.NextDouble() * 4;

    if (clock >= s.NextFlicker && clock >= s.FlickerEnd)
    {
        bool heavy = s.Flicker >= 2;
        s.FlickerEnd = clock + (heavy ? 0.25 + rnd.NextDouble() * 0.6 : 0.1 + rnd.NextDouble() * 0.25);
        s.NextFlicker = s.FlickerEnd + (heavy ? 1.5 + rnd.NextDouble() * 3.5 : 3 + rnd.NextDouble() * 7);
    }
    s.Flickering = clock < s.FlickerEnd;
}

float FlickerLevel(Sign s)
{
    if (!s.Flickering || s.Booting)
        return 1f;

    double r = rnd.NextDouble();
    if (s.Flicker >= 2)
        return r < 0.25 ? 0f : (float)(0.08 + rnd.NextDouble() * 0.6);
    return r < 0.35 ? 1f : (float)(0.35 + rnd.NextDouble() * 0.45);
}

void StartBoot()
{
    foreach (Sign s in signs)
        StartBoot(s);
}

void StartBoot(Sign s)
{
    s.Booting = bootEnabled && s.Boot;
    s.BootStart = clock;
    s.LastDraw = -1;
}

void LoadOwnConfig()
{
    MyIniParseResult result;
    if (!ini.TryParse(Me.CustomData, out result))
        ini.Clear();

    bool changed = false;
    if (!ini.ContainsKey(cfgSection, "Tag"))
    {
        ini.Set(cfgSection, "Tag", signTag);
        ini.SetComment(cfgSection, "Tag", "Add this to the name of every LCD that should become a sign");
        changed = true;
    }
    if (!ini.ContainsKey(cfgSection, "BootScreen"))
    {
        ini.Set(cfgSection, "BootScreen", bootEnabled);
        ini.SetComment(cfgSection, "BootScreen", "Play the boot-up sequence on every sign when the script starts or power returns");
        changed = true;
    }
    if (!ini.ContainsKey(cfgSection, "BootSeconds"))
    {
        ini.Set(cfgSection, "BootSeconds", bootSeconds);
        ini.SetComment(cfgSection, "BootSeconds", "Length of the boot-up sequence in seconds (1 to 10)");
        changed = true;
    }
    if (!ini.ContainsKey(cfgSection, "ScreenTitle"))
    {
        ini.Set(cfgSection, "ScreenTitle", btTitle);
        ini.SetComment(cfgSection, "ScreenTitle", "Title this block's own screen settles on after booting");
        changed = true;
    }
    btTitle = ini.Get(cfgSection, "ScreenTitle").ToString(btTitle);
    signTag = ini.Get(cfgSection, "Tag").ToString(signTag);
    bootEnabled = ini.Get(cfgSection, "BootScreen").ToBoolean(bootEnabled);
    bootSeconds = Math.Max(1, Math.Min(10, ini.Get(cfgSection, "BootSeconds").ToDouble(bootSeconds)));
    if (signTag.Length == 0)
        signTag = "[Sign]";
    if (changed)
        Me.CustomData = ini.ToString();
}

void Rescan()
{
    sinceScan = 0;
    found.Clear();
    GridTerminalSystem.GetBlocksOfType(found, b => b.CustomName.Contains(signTag) && b.IsSameConstructAs(Me) && (b is IMyTextSurface || b is IMyTextSurfaceProvider));

    HashSet<long> alive = new HashSet<long>();
    List<Sign> newSigns = new List<Sign>();
    foreach (IMyTerminalBlock block in found)
    {
        alive.Add(block.EntityId);
        Sign s;
        if (!byId.TryGetValue(block.EntityId, out s))
        {
            s = new Sign();
            s.Block = block;
            byId[block.EntityId] = s;
            signs.Add(s);
            newSigns.Add(s);
        }
        s.Block = block;
        Configure(s);
    }
    foreach (Sign s in newSigns)
        StartBoot(s);

    for (int i = signs.Count - 1; i >= 0; i--)
    {
        if (!alive.Contains(signs[i].Block.EntityId))
        {
            Release(signs[i]);
            byId.Remove(signs[i].Block.EntityId);
            signs.RemoveAt(i);
        }
    }
}

void Configure(Sign s)
{
    MyIni cfg = new MyIni();
    string data = s.Block.CustomData ?? "";
    MyIniParseResult result;

    if (data.Trim().Length == 0)
    {
        // A blank LCD gets a template to edit; a block with other data in it is left alone
        s.Block.CustomData = "[Sign]\nTitle=SECURITY\nSubtitle=ADMIN\nAccent=Gold\nArrow=None\nSurface=0\nScan=true\nBoot=true\nFlicker=None\n";
        data = s.Block.CustomData;
    }

    if (!cfg.TryParse(data, out result) || !cfg.ContainsSection(signSection))
    {
        s.Title = "SIGN";
        s.Subtitle = "NO [SIGN] SECTION IN CUSTOM DATA";
        s.Accent = cRed;
        s.Arrow = "none";
        s.Scan = true;
        s.Valid = false;
        s.Surface = GetSurface(s, 0);
        s.LastData = data;
        return;
    }

    if (s.LastData == data && s.Surface != null)
        return;
    s.LastData = data;

    s.Title = cfg.Get(signSection, "Title").ToString("SIGN").ToUpper();
    s.Subtitle = cfg.Get(signSection, "Subtitle").ToString("").ToUpper();
    s.Accent = AccentColor(cfg.Get(signSection, "Accent").ToString("Gold"));
    s.Arrow = cfg.Get(signSection, "Arrow").ToString("None").Trim().ToLower();
    s.Scan = cfg.Get(signSection, "Scan").ToBoolean(true);
    s.Boot = cfg.Get(signSection, "Boot").ToBoolean(true);
    s.Flicker = FlickerSetting(cfg.Get(signSection, "Flicker").ToString("None"));
    s.Valid = true;

    IMyTextSurface surface = GetSurface(s, cfg.Get(signSection, "Surface").ToInt32(0));
    if (surface != s.Surface)
    {
        s.Surface = surface;
        s.ModeSet = false;
    }
}

IMyTextSurface GetSurface(Sign s, int index)
{
    IMyTextSurface direct = s.Block as IMyTextSurface;
    if (direct != null)
        return direct;

    IMyTextSurfaceProvider provider = s.Block as IMyTextSurfaceProvider;
    if (provider == null || provider.SurfaceCount <= 0)
        return null;
    return provider.GetSurface(Math.Max(0, Math.Min(index, provider.SurfaceCount - 1)));
}

int FlickerSetting(string name)
{
    switch ((name ?? "").Trim().ToLower())
    {
        case "true":
        case "on":
        case "yes":
        case "1":
        case "light": return 1;
        case "heavy":
        case "2": return 2;
        default: return 0;
    }
}

Color AccentColor(string name)
{
    switch ((name ?? "").Trim().ToLower())
    {
        case "amber": return cAmber;
        case "cyan": return cCyan;
        case "mint":
        case "green": return cMint;
        case "red": return cRed;
        case "orange": return cOrange;
        default: return cGold;
    }
}

void Release(Sign s)
{
    if (s.Surface != null && s.ModeSet)
    {
        s.Surface.ContentType = ContentType.TEXT_AND_IMAGE;
        s.ModeSet = false;
    }
}

void ReleaseAll()
{
    foreach (Sign s in signs)
        Release(s);
}

Color Scale(Color c, float f)
{
    return new Color((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
}

void Rect(ref MySpriteDrawFrame f, float cx, float cy, float w, float h, Color color)
{
    f.Add(new MySprite
    {
        Type = SpriteType.TEXTURE,
        Data = "SquareSimple",
        Position = new Vector2(cx, cy),
        Size = new Vector2(w, h),
        Color = dim < 1f ? Scale(color, dim) : color,
        Alignment = TextAlignment.CENTER
    });
}

void Txt(ref MySpriteDrawFrame f, string text, float x, float y, float scale, Color color)
{
    f.Add(new MySprite
    {
        Type = SpriteType.TEXT,
        Data = text,
        Position = new Vector2(x, y),
        RotationOrScale = scale,
        Color = dim < 1f ? Scale(color, dim) : color,
        Alignment = TextAlignment.CENTER,
        FontId = "White"
    });
}

float FitScale(string text, float maxWidth, float wanted)
{
    float need = Math.Max(1, text.Length) * 14f;
    return Math.Max(0.3f, Math.Min(wanted, maxWidth / need));
}

void Draw(Sign s)
{
    IMyTextSurface surface = s.Surface;
    if (surface == null)
        return;

    if (!s.ModeSet)
    {
        surface.ContentType = ContentType.SCRIPT;
        surface.Script = "";
        s.ModeSet = true;
    }

    dim = FlickerLevel(s);

    if (s.Booting)
    {
        double t = clock - s.BootStart;
        if (t < bootSeconds)
        {
            DrawBoot(s, (float)t, (float)bootSeconds);
            return;
        }
        s.Booting = false;
    }

    Vector2 view = surface.SurfaceSize;
    Vector2 tex = surface.TextureSize;
    Vector2 off = new Vector2(Math.Max(0f, (tex.X - view.X) / 2f), Math.Max(0f, (tex.Y - view.Y) / 2f));
    float ts = Math.Max(0.35f, Math.Min(1.4f, Math.Min(view.X / 512f, view.Y / 256f)));
    float pad = Math.Max(10f, 22f * ts);
    float cx = off.X + view.X / 2f;
    float cy = off.Y + view.Y / 2f;
    bool hasSub = s.Subtitle.Length > 0;

    // Background is a sprite rather than ScriptBackgroundColor, and every couple of seconds a see-through sprite
    // is put at the very front so servers re-send the whole screen to clients that missed part of it.
    MySpriteDrawFrame f = surface.DrawFrame();
    if (((int)(clock / 2.0)) % 2 == 1)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", tex / 2f, new Vector2(1f, 1f), new Color(0, 0, 0, 0)));
    Rect(ref f, tex.X / 2f, tex.Y / 2f, tex.X + 2f, tex.Y + 2f, cPanel);

    if (s.Scan)
    {
        float sweep = off.Y + (float)(((clock / 8.0) % 1.0) * view.Y);
        Rect(ref f, cx, sweep, view.X - 2f * pad, Math.Max(2f, 3f * ts), Scale(cCyan, 0.12f));
        Rect(ref f, cx, sweep - 6f * ts, view.X - 2f * pad, Math.Max(1f, 2f * ts), Scale(cCyan, 0.06f));
    }

    // gold corner brackets
    float arm = Math.Max(12f, 40f * ts), th = Math.Max(2f, 5f * ts), inset = 4f;
    float x0 = off.X + inset, y0 = off.Y + inset, x1 = off.X + view.X - inset, y1 = off.Y + view.Y - inset;
    Color bc = s.Accent;
    Rect(ref f, x0 + arm / 2f, y0 + th / 2f, arm, th, bc);
    Rect(ref f, x0 + th / 2f, y0 + arm / 2f, th, arm, bc);
    Rect(ref f, x1 - arm / 2f, y0 + th / 2f, arm, th, bc);
    Rect(ref f, x1 - th / 2f, y0 + arm / 2f, th, arm, bc);
    Rect(ref f, x0 + arm / 2f, y1 - th / 2f, arm, th, bc);
    Rect(ref f, x0 + th / 2f, y1 - arm / 2f, th, arm, bc);
    Rect(ref f, x1 - arm / 2f, y1 - th / 2f, arm, th, bc);
    Rect(ref f, x1 - th / 2f, y1 - arm / 2f, th, arm, bc);

    // room kept free on the sides for an arrow
    bool sideArrow = s.Arrow == "left" || s.Arrow == "right";
    bool vertArrow = s.Arrow == "up" || s.Arrow == "down";
    float arrowRoom = sideArrow ? view.X * 0.2f : 0f;
    float textCx = cx + (s.Arrow == "left" ? arrowRoom / 2f : s.Arrow == "right" ? -arrowRoom / 2f : 0f);
    float textWidth = view.X - 4f * pad - arrowRoom;
    float vertRoom = vertArrow ? view.Y * 0.22f : 0f;
    float textCy = cy + (s.Arrow == "up" ? vertRoom / 2f : s.Arrow == "down" ? -vertRoom / 2f : 0f);

    float titleScale = FitScale(s.Title, textWidth, ts * (hasSub ? 3.0f : 3.6f));
    float titleH = 32f * titleScale;
    float subScale = FitScale(s.Subtitle, textWidth, ts * 1.5f);
    float subH = 32f * subScale;
    float ruleH = Math.Max(2f, 4f * ts);
    float gap = 12f * ts;

    float groupH = titleH + (hasSub ? gap + ruleH + gap + subH : 0f);
    float y = textCy - groupH / 2f;
    Txt(ref f, s.Title, textCx, y, titleScale, s.Accent);

    if (hasSub)
    {
        y += titleH + gap;
        float ruleW = Math.Min(textWidth, Math.Max(s.Title.Length * 14f * titleScale, s.Subtitle.Length * 14f * subScale));
        Rect(ref f, textCx, y + ruleH / 2f, ruleW, ruleH, cAmber);
        y += ruleH + gap;
        Txt(ref f, s.Subtitle, textCx, y, subScale, cCyan);
    }

    if (sideArrow)
    {
        bool left = s.Arrow == "left";
        float ax = left ? off.X + pad + arrowRoom / 2f : off.X + view.X - pad - arrowRoom / 2f;
        DrawSideArrow(ref f, ax, cy, Math.Min(arrowRoom, view.Y * 0.5f), left, s.Accent);
    }
    if (vertArrow)
    {
        bool up = s.Arrow == "up";
        float ay = up ? off.Y + pad + vertRoom / 2f : off.Y + view.Y - pad - vertRoom / 2f;
        DrawVertArrow(ref f, cx, ay, Math.Min(vertRoom, view.X * 0.3f), up, s.Accent);
    }

    f.Dispose();
}

bool BootCheck(Sign s, int index)
{
    switch (index)
    {
        case 0: return s.Surface != null;
        case 2: return s.Valid;
        default: return true;
    }
}

void DrawBoot(Sign s, float t, float total)
{
    IMyTextSurface surface = s.Surface;
    float f4 = total / 4f;
    Vector2 view = surface.SurfaceSize;
    Vector2 tex = surface.TextureSize;
    Vector2 off = new Vector2(Math.Max(0f, (tex.X - view.X) / 2f), Math.Max(0f, (tex.Y - view.Y) / 2f));
    float ts = Math.Max(0.35f, Math.Min(1.0f, Math.Min(view.X / 700f, view.Y / 340f)));
    bool compact = view.Y < 150f;
    float pad = Math.Max(10f, 18f * ts);
    float lineH = 30f * ts;
    float left = off.X + pad;
    float right = off.X + view.X - pad;
    float cx = off.X + view.X / 2f;

    MySpriteDrawFrame f = surface.DrawFrame();
    if (((int)(clock / 2.0)) % 2 == 1)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", tex / 2f, new Vector2(1f, 1f), new Color(0, 0, 0, 0)));
    Rect(ref f, tex.X / 2f, tex.Y / 2f, tex.X + 2f, tex.Y + 2f, cPanel);

    // scan line sweeping down the screen
    float sweep = off.Y + (((t / 1.3f) % 1f) * view.Y);
    Rect(ref f, cx, sweep, view.X - 2f * pad, Math.Max(2f, 3f * ts), Scale(cCyan, 0.22f));
    Rect(ref f, cx, sweep - 6f * ts, view.X - 2f * pad, Math.Max(1f, 2f * ts), Scale(cCyan, 0.1f));

    float arm = Math.Max(10f, 36f * ts), th = Math.Max(2f, 4f * ts), inset = 3f;
    float x0 = off.X + inset, y0 = off.Y + inset, x1 = off.X + view.X - inset, y1 = off.Y + view.Y - inset;
    Rect(ref f, x0 + arm / 2f, y0 + th / 2f, arm, th, cGold);
    Rect(ref f, x0 + th / 2f, y0 + arm / 2f, th, arm, cGold);
    Rect(ref f, x1 - arm / 2f, y0 + th / 2f, arm, th, cGold);
    Rect(ref f, x1 - th / 2f, y0 + arm / 2f, th, arm, cGold);
    Rect(ref f, x0 + arm / 2f, y1 - th / 2f, arm, th, cGold);
    Rect(ref f, x0 + th / 2f, y1 - arm / 2f, th, arm, cGold);
    Rect(ref f, x1 - arm / 2f, y1 - th / 2f, arm, th, cGold);
    Rect(ref f, x1 - th / 2f, y1 - arm / 2f, th, arm, cGold);

    // header: brand line, then this sign's title
    float y = off.Y + pad;
    if (!compact && t >= 0.15f * f4)
        Txt(ref f, bootBrand, cx, y, ts * 0.8f, cCyan);
    if (!compact)
        y += lineH * 0.9f;

    float titleScale = FitScale(s.Title, view.X - 4f * pad, compact ? ts * 1.2f : ts * 1.8f);
    if (t >= 0.3f * f4)
        Txt(ref f, s.Title, cx, y, titleScale, s.Accent);
    y += lineH * (compact ? 1.3f : 2.0f);
    float ruleW = (view.X - 4f * pad) * Math.Min(1f, t / (0.6f * f4));
    Rect(ref f, cx, y, ruleW, Math.Max(2f, 3f * ts), cAmber);
    y += lineH * 0.6f;

    float barH = Math.Max(8f, 14f * ts);
    float barY = off.Y + view.Y - pad - barH / 2f;
    float statusY = barY - barH / 2f - lineH - 4f * ts;
    float progress = Math.Min(1f, t / total);
    bool online = t >= 3.3f * f4;

    bool anyFail = false;
    for (int i = 0; i < bootLabels.Length; i++)
    {
        if (!BootCheck(s, i))
            anyFail = true;
    }

    // check lines: each starts, shows dots for a moment, then OK (or FAIL)
    int fit = compact ? 0 : Math.Max(0, (int)Math.Floor((statusY - y) / lineH));
    if (fit > 0)
    {
        int count = Math.Max(4, Math.Min(bootLabels.Length, fit));
        float step = 2.6f / count;
        float okAfter = Math.Min(0.5f, step * 0.85f);
        int visible = 0;
        for (int i = 0; i < count; i++)
        {
            if (t >= (0.7f + step * i) * f4)
                visible = i + 1;
        }
        int first = Math.Max(0, visible - fit);
        for (int i = first; i < visible; i++)
        {
            float ly = y + (i - first) * lineH;
            bool ok = t >= (0.7f + step * i + okAfter) * f4;
            bool passed = BootCheck(s, i);
            LeftTxt(ref f, "> " + bootLabels[i], left, ly, ts * 0.85f, ok ? (passed ? cCyan : cRed) : cValue);
            if (ok)
                RightTxt(ref f, passed ? "OK" : "FAIL", right, ly, ts * 0.85f, passed ? cMint : cRed);
            else
                RightTxt(ref f, new string('.', 1 + ((int)(t * 5f) % 3)), right, ly, ts * 0.85f, cAmber);
        }
    }

    if (online)
    {
        bool on = ((int)(t * 4f) % 2) == 0;
        Color c = anyFail ? cRed : cMint;
        if (!compact)
            Txt(ref f, anyFail ? "SYSTEM CHECK FAILED" : "ALL SYSTEMS NOMINAL", cx, statusY, ts * 0.9f, on ? c : Scale(c, 0.45f));
    }
    else if (!compact)
    {
        LeftTxt(ref f, "INITIALISING", left, statusY, ts * 0.8f, cAmber);
        RightTxt(ref f, ((int)(progress * 100f)).ToString() + "%", right, statusY, ts * 0.8f, cValue);
    }

    float bw = right - left;
    Color fill = online ? (anyFail ? cRed : cMint) : cGold;
    Rect(ref f, left + bw / 2f, barY, bw, barH, cAmberDim);
    Rect(ref f, left + bw / 2f, barY, bw - 2f, barH - 2f, cTrack);
    float fw = (bw - 4f) * progress;
    if (fw > 0f)
        Rect(ref f, left + 2f + fw / 2f, barY, fw, barH - 4f, fill);
    for (int q = 1; q < 4; q++)
        Rect(ref f, left + bw * q / 4f, barY, 1f, barH - 4f, cTrack);

    f.Dispose();
}

void LeftTxt(ref MySpriteDrawFrame f, string text, float x, float y, float scale, Color color)
{
    f.Add(new MySprite { Type = SpriteType.TEXT, Data = text, Position = new Vector2(x, y), RotationOrScale = scale, Color = color, Alignment = TextAlignment.LEFT, FontId = "White" });
}

void RightTxt(ref MySpriteDrawFrame f, string text, float x, float y, float scale, Color color)
{
    f.Add(new MySprite { Type = SpriteType.TEXT, Data = text, Position = new Vector2(x, y), RotationOrScale = scale, Color = color, Alignment = TextAlignment.RIGHT, FontId = "White" });
}

// Arrows are built from blocks so they stay sharp and need no textures
void DrawSideArrow(ref MySpriteDrawFrame f, float cx, float cy, float size, bool left, Color c)
{
    float dir = left ? -1f : 1f;
    float shaft = size * 0.55f, thick = Math.Max(4f, size * 0.16f);
    Rect(ref f, cx - dir * size * 0.1f, cy, shaft, thick, c);
    int steps = 6;
    for (int i = 0; i < steps; i++)
    {
        float t = i / (float)(steps - 1);
        float hx = cx + dir * (size * 0.1f + shaft / 2f - size * 0.34f * t);
        float hh = size * 0.34f * t + thick;
        Rect(ref f, hx, cy, size * 0.06f, hh * 2f, c);
    }
}

void DrawVertArrow(ref MySpriteDrawFrame f, float cx, float cy, float size, bool up, Color c)
{
    float dir = up ? -1f : 1f;
    float shaft = size * 0.55f, thick = Math.Max(4f, size * 0.16f);
    Rect(ref f, cx, cy - dir * size * 0.1f, thick, shaft, c);
    int steps = 6;
    for (int i = 0; i < steps; i++)
    {
        float t = i / (float)(steps - 1);
        float hy = cy + dir * (size * 0.1f + shaft / 2f - size * 0.34f * t);
        float hw = size * 0.34f * t + thick;
        Rect(ref f, cx, hy, hw * 2f, size * 0.06f, c);
    }
}

//---------------------------------------------
// Boot-up screen
// Plays an Expanse style boot-up sequence on this programmable block's own screen when the script starts
// (again after a power loss, or with the argument "boot") and then settles on a JK-OS status screen.
// Options in the block's Custom Data: BootScreen, BootSeconds, ScreenTitle.
//---------------------------------------------

string btTitle = "JK-OS // KANE TELEMETRY";  // [CD] ScreenTitle
const string btSubtitle = "EXPANSE SIGNS";

IMyTextSurface btSurface = null;
bool btModeSet = false;
bool btBooting = false;
bool btFault = false;
double btStartTime = 0;
double btClock = 0;
double btLastDraw = -1;

static readonly Color btPanel = new Color(14, 28, 38);
static readonly Color btGold = new Color(255, 196, 40);
static readonly Color btAmber = new Color(232, 150, 30);
static readonly Color btAmberDim = new Color(120, 80, 20);
static readonly Color btCyan = new Color(30, 225, 245);
static readonly Color btMint = new Color(70, 245, 170);
static readonly Color btAlert = new Color(255, 70, 50);
static readonly Color btOrange = new Color(255, 110, 35);
static readonly Color btYellow = new Color(255, 200, 40);
static readonly Color btValue = new Color(235, 245, 250);
static readonly Color btTrack = new Color(20, 40, 52);

static readonly string[] btLabels = { "DISPLAY DRIVER", "SIGN REGISTRY", "CUSTOM DATA", "PANEL POWER", "SCAN MODULE", "TIME SYNC", "VELOCITY LOCK", "LINK HANDSHAKE" };

void BtStart()
{
    if (!bootEnabled || btFault)
        return;

    btBooting = true;
    btStartTime = btClock;
    btLastDraw = -1;
}

// Called once per run. Never lets a drawing problem stop the script: on any exception the screen is left alone.
void BtUpdate()
{
    double dt = Math.Max(Runtime.TimeSinceLastRun.TotalSeconds, 0);
    btClock += dt;

    if (btFault)
        return;

    try
    {
        if (btSurface == null)
        {
            if (Me.SurfaceCount <= 0)
            {
                btFault = true;
                return;
            }
            btSurface = Me.GetSurface(0);
        }

        bool taken = BtSurfaceInUse();
        if (!bootEnabled || taken)
        {
            if (btModeSet && !taken)
                btSurface.ContentType = ContentType.TEXT_AND_IMAGE;
            btModeSet = false;
            btBooting = false;
            return;
        }

        if (!btModeSet)
        {
            btSurface.ContentType = ContentType.SCRIPT;
            btSurface.Script = "";
            btModeSet = true;
        }

        // A long gap between two runs means the block had no power: replay the boot-up
        if (dt > 2.0)
            BtStart();

        if (btBooting)
        {
            double t = btClock - btStartTime;
            if (t < bootSeconds)
            {
                if (btLastDraw < 0 || btClock - btLastDraw >= 0.05)
                {
                    btLastDraw = btClock;
                    BtDrawBoot((float)t, (float)bootSeconds);
                }
                return;
            }
            btBooting = false;
            btLastDraw = -1;
        }

        if (btLastDraw < 0 || btClock - btLastDraw >= 0.2)
        {
            btLastDraw = btClock;
            BtDrawSettled();
        }
    }
    catch (Exception)
    {
        btFault = true;
    }
}

Color BtScale(Color c, float f)
{
    return new Color((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
}

void BtRect(ref MySpriteDrawFrame frame, float cx, float cy, float w, float h, Color color)
{
    frame.Add(new MySprite
    {
        Type = SpriteType.TEXTURE,
        Data = "SquareSimple",
        Position = new Vector2(cx, cy),
        Size = new Vector2(w, h),
        Color = color,
        Alignment = TextAlignment.CENTER
    });
}

void BtTxt(ref MySpriteDrawFrame frame, string text, float x, float y, float scale, Color color, TextAlignment align)
{
    frame.Add(new MySprite
    {
        Type = SpriteType.TEXT,
        Data = text,
        Position = new Vector2(x, y),
        RotationOrScale = scale,
        Color = color,
        Alignment = align,
        FontId = "White"
    });
}

void BtBar(ref MySpriteDrawFrame frame, float x, float cy, float width, float height, float ratio, Color fill)
{
    if (width < 6)
        return;

    ratio = Math.Max(0f, Math.Min(1f, ratio));
    BtRect(ref frame, x + width / 2f, cy, width, height, btAmberDim);
    BtRect(ref frame, x + width / 2f, cy, width - 2f, height - 2f, btTrack);
    float fw = (width - 4f) * ratio;
    if (fw > 0f)
        BtRect(ref frame, x + 2f + fw / 2f, cy, fw, height - 4f, fill);
    for (int q = 1; q < 4; q++)
        BtRect(ref frame, x + width * q / 4f, cy, 1f, height - 4f, btTrack);
}

// The background is a full-size sprite rather than ScriptBackgroundColor. Multiplayer: every couple of seconds a
// see-through sprite is added at the very front, which shifts every sprite's position so the whole screen is
// re-sent to clients that missed part of it.
MySpriteDrawFrame BtBegin(Vector2 tex)
{
    MySpriteDrawFrame frame = btSurface.DrawFrame();
    if (((int)(btClock / 2.0)) % 2 == 1)
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", tex / 2f, new Vector2(1f, 1f), new Color(0, 0, 0, 0)));
    BtRect(ref frame, tex.X / 2f, tex.Y / 2f, tex.X + 2f, tex.Y + 2f, btPanel);
    return frame;
}

void BtBrackets(ref MySpriteDrawFrame frame, Vector2 off, Vector2 view, float ts)
{
    float arm = Math.Max(10f, 36f * ts), th = Math.Max(2f, 4f * ts), inset = 3f;
    float x0 = off.X + inset, y0 = off.Y + inset, x1 = off.X + view.X - inset, y1 = off.Y + view.Y - inset;
    BtRect(ref frame, x0 + arm / 2f, y0 + th / 2f, arm, th, btGold);
    BtRect(ref frame, x0 + th / 2f, y0 + arm / 2f, th, arm, btGold);
    BtRect(ref frame, x1 - arm / 2f, y0 + th / 2f, arm, th, btGold);
    BtRect(ref frame, x1 - th / 2f, y0 + arm / 2f, th, arm, btGold);
    BtRect(ref frame, x0 + arm / 2f, y1 - th / 2f, arm, th, btGold);
    BtRect(ref frame, x0 + th / 2f, y1 - arm / 2f, th, arm, btGold);
    BtRect(ref frame, x1 - arm / 2f, y1 - th / 2f, arm, th, btGold);
    BtRect(ref frame, x1 - th / 2f, y1 - arm / 2f, th, arm, btGold);
}

void BtDrawBoot(float t, float total)
{
    float f = total / 4f;
    Vector2 view = btSurface.SurfaceSize;
    Vector2 tex = btSurface.TextureSize;
    Vector2 off = new Vector2(Math.Max(0f, (tex.X - view.X) / 2f), Math.Max(0f, (tex.Y - view.Y) / 2f));
    float ts = Math.Max(0.35f, Math.Min(1.0f, Math.Min(view.X / 700f, view.Y / 340f)));
    bool compact = view.Y < 150f;
    float pad = Math.Max(10f, 18f * ts);
    float lineH = 30f * ts;
    float left = off.X + pad;
    float right = off.X + view.X - pad;
    float cx = off.X + (view.X / 2f);

    MySpriteDrawFrame frame = BtBegin(tex);

    // scan line sweeping down the screen
    float sweep = off.Y + (((t / 1.3f) % 1f) * view.Y);
    BtRect(ref frame, cx, sweep, view.X - (2f * pad), Math.Max(2f, 3f * ts), BtScale(btCyan, 0.22f));
    BtRect(ref frame, cx, sweep - (6f * ts), view.X - (2f * pad), Math.Max(1f, 2f * ts), BtScale(btCyan, 0.1f));

    BtBrackets(ref frame, off, view, ts);

    // header
    float y = off.Y + pad;
    if (!compact && t >= 0.15f * f)
        BtTxt(ref frame, btTitle, cx, y, ts * 0.8f, btCyan, TextAlignment.CENTER);
    if (!compact)
        y += lineH * 0.9f;

    string title = btSubtitle.ToUpper();
    float titleScale = compact ? ts * 1.2f : ts * 1.8f;
    float titleFit = (view.X - (4f * pad)) / (Math.Max(1, title.Length) * 10.5f);
    if (titleScale > titleFit)
        titleScale = Math.Max(0.3f, titleFit);
    if (t >= 0.3f * f)
        BtTxt(ref frame, title, cx, y, titleScale, btGold, TextAlignment.CENTER);
    y += lineH * (compact ? 1.3f : 2.0f);
    float ruleW = (view.X - (4f * pad)) * Math.Min(1f, t / (0.6f * f));
    BtRect(ref frame, cx, y, ruleW, Math.Max(2f, 3f * ts), btAmber);
    y += lineH * 0.6f;

    // progress bar and status row at the bottom
    float barH = Math.Max(8f, 14f * ts);
    float barY = off.Y + view.Y - pad - (barH / 2f);
    float statusY = barY - (barH / 2f) - lineH - (4f * ts);
    float progress = Math.Min(1f, t / total);
    bool online = t >= 3.3f * f;

    bool anyFail = false;
    for (int i = 0; i < btLabels.Length; i++)
    {
        if (!BtCheck(i))
        {
            anyFail = true;
            break;
        }
    }

    // check lines: each starts, shows dots for a moment, then OK (or FAIL if that part was not found)
    int fit = Math.Max(1, (int)Math.Floor((statusY - y) / lineH));
    int count = Math.Max(4, Math.Min(btLabels.Length, fit));
    float step = 2.6f / count;
    float okAfter = Math.Min(0.5f, step * 0.85f);
    int visible = 0;
    for (int i = 0; i < count; i++)
    {
        if (t >= (0.7f + (step * i)) * f)
            visible = i + 1;
    }
    int first = Math.Max(0, visible - fit);
    for (int i = first; i < visible; i++)
    {
        float ly = y + ((i - first) * lineH);
        bool ok = t >= (0.7f + (step * i) + okAfter) * f;
        bool passed = BtCheck(i);
        BtTxt(ref frame, "> " + btLabels[i], left, ly, ts * 0.85f, ok ? (passed ? btCyan : btAlert) : btValue, TextAlignment.LEFT);
        if (ok)
            BtTxt(ref frame, passed ? "OK" : "FAIL", right, ly, ts * 0.85f, passed ? btMint : btAlert, TextAlignment.RIGHT);
        else
            BtTxt(ref frame, new string('.', 1 + ((int)(t * 5f) % 3)), right, ly, ts * 0.85f, btAmber, TextAlignment.RIGHT);
    }

    if (online)
    {
        bool on = ((int)(t * 4f) % 2) == 0;
        Color c = anyFail ? btAlert : btMint;
        BtTxt(ref frame, anyFail ? "SYSTEM CHECK FAILED" : "ALL SYSTEMS NOMINAL", cx, statusY, ts * 0.9f, on ? c : BtScale(c, 0.45f), TextAlignment.CENTER);
    }
    else
    {
        BtTxt(ref frame, "INITIALISING", left, statusY, ts * 0.8f, btAmber, TextAlignment.LEFT);
        BtTxt(ref frame, ((int)(progress * 100f)).ToString() + "%", right, statusY, ts * 0.8f, btValue, TextAlignment.RIGHT);
    }
    BtBar(ref frame, left, barY, right - left, barH, progress, online ? (anyFail ? btAlert : btMint) : btGold);

    frame.Dispose();
}

// The screen the boot-up settles on
void BtDrawSettled()
{
    Vector2 view = btSurface.SurfaceSize;
    Vector2 tex = btSurface.TextureSize;
    Vector2 off = new Vector2(Math.Max(0f, (tex.X - view.X) / 2f), Math.Max(0f, (tex.Y - view.Y) / 2f));
    float ts = Math.Max(0.35f, Math.Min(1.0f, Math.Min(view.X / 700f, view.Y / 340f)));
    bool compact = view.Y < 150f;
    float pad = Math.Max(10f, 18f * ts);
    float lineH = 30f * ts;
    float left = off.X + pad;
    float right = off.X + view.X - pad;
    float cx = off.X + (view.X / 2f);

    MySpriteDrawFrame frame = BtBegin(tex);

    // slow, faint scan line
    float sweep = off.Y + (float)(((btClock / 7.0) % 1.0) * view.Y);
    BtRect(ref frame, cx, sweep, view.X - (2f * pad), Math.Max(2f, 3f * ts), BtScale(btCyan, 0.12f));
    BtRect(ref frame, cx, sweep - (6f * ts), view.X - (2f * pad), Math.Max(1f, 2f * ts), BtScale(btCyan, 0.06f));

    BtBrackets(ref frame, off, view, ts);

    string title = btTitle ?? "";
    float titleScale = Math.Max(0.3f, Math.Min(ts * 1.5f, (view.X - (4f * pad)) / (Math.Max(1, title.Length) * 10.5f)));
    float titleH = 30f * titleScale;
    float ruleH = Math.Max(2f, 3f * ts);
    float ruleW = Math.Min(view.X - (4f * pad), title.Length * 10.5f * titleScale);

    if (compact)
    {
        BtTxt(ref frame, title, cx, off.Y + ((view.Y - titleH) / 2f), titleScale, btGold, TextAlignment.CENTER);
    }
    else
    {
        float groupH = titleH + (lineH * 0.5f) + ruleH + (lineH * 0.5f) + lineH;
        float y = off.Y + ((view.Y - groupH) / 2f) - (lineH * 0.4f);
        BtTxt(ref frame, title, cx, y, titleScale, btGold, TextAlignment.CENTER);
        y += titleH + (lineH * 0.5f);
        BtRect(ref frame, cx, y + (ruleH / 2f), ruleW, ruleH, btAmber);
        y += ruleH + (lineH * 0.5f);
        BtTxt(ref frame, btSubtitle.ToUpper(), cx, y, ts * 0.9f, btCyan, TextAlignment.CENTER);

        // status row
        Color statusColor;
        string status = BtStatus(out statusColor);
        float statusY = off.Y + view.Y - pad - lineH;
        BtRect(ref frame, cx, statusY - (lineH * 0.3f), view.X - (2f * pad), Math.Max(1f, 2f * ts), BtScale(btAmber, 0.5f));
        BtTxt(ref frame, status, cx, statusY, ts * 0.8f, statusColor, TextAlignment.CENTER);
        if (view.X >= 400f)
        {
            BtTxt(ref frame, BtLeft(), left, statusY, ts * 0.8f, btValue, TextAlignment.LEFT);
            BtTxt(ref frame, BtRight(), right, statusY, ts * 0.8f, btValue, TextAlignment.RIGHT);
        }
    }

    frame.Dispose();
}

bool BtSurfaceInUse()
{
    // The block's own screen is left alone if it has been tagged as a sign
    foreach (Sign s in signs)
    {
        if (s.Block.EntityId == Me.EntityId)
            return true;
    }
    return false;
}

// Live check behind each boot line; lines past the real checks always pass
bool BtCheck(int index)
{
    switch (index)
    {
        case 0: return Me.SurfaceCount > 0;
        case 1: return signs.Count > 0;
        default: return true;
    }
}

string BtStatus(out Color color)
{
    bool blink = ((int)(btClock * 2.0) % 2) == 0;

    if (stopped)
    {
        color = btAmber;
        return "STOPPED";
    }
    if (signs.Count == 0)
    {
        color = blink ? btAlert : BtScale(btAlert, 0.45f);
        return "NO SIGNS FOUND";
    }
    color = btMint;
    return "ALL SYSTEMS NOMINAL";
}

string BtLeft()
{
    return "SIGNS " + signs.Count;
}

string BtRight()
{
    return "TAG " + signTag.ToUpper();
}

