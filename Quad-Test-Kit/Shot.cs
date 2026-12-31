using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Re4QuadExtremeEditor;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Forms;

// Pictures of the main window, its menus and the other windows. See shot.sh
static class Shot
{
    const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
    static MainForm f;
    static readonly HashSet<Form> done = new HashSet<Form>();

    // ---- helpers: private members of the main window are reached by name
    static object Field(string name) { return typeof(MainForm).GetField(name, BF).GetValue(f); }
    static object Call(string name, params object[] args) { return typeof(MainForm).GetMethod(name, BF).Invoke(f, args); }
    static bool Open(string path)   // like File > Open; the type is the extension: "AEV", "ITA", "SMD"...
    { return (bool)Call("OpenFile", path, Path.GetExtension(path).TrimStart('.').ToUpperInvariant(), null); }
    static void Wait(int ms) { for (int i = 0; i < ms; i += 40) { Application.DoEvents(); System.Threading.Thread.Sleep(40); } }
    static IEnumerable<Control> All(Control c) { return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(All(x))); }

    static void Start(string language, string theme)
    {
        File.WriteAllText(Consts.ConfigsFileDiretory, "{\"Configs\":{\"DarkMode\":" + (theme == "Light" ? "false" : "true") + ",\"PinkTheme\":" + (theme == "Pink" ? "true" : "false")
            + ",\"LoadLangTranslation\":true,\"LangID\":\"" + language + "\"}}");
        AppDomain.CurrentDomain.UnhandledException += (s, e) => Console.WriteLine("UNHANDLED " + e.ExceptionObject);
        Application.ThreadException += (s, e) => { bad++; Console.WriteLine("ERROR " + e.Exception); };
        f = new MainForm(null);
        // Mono's property grid raises this event in an endless loop
        var grid = Field("propertyGridObjs");
        var handler = typeof(MainForm).GetMethod("PropertyGridObjs_SelectedObjectsChanged", BF);
        if (handler != null) grid.GetType().GetEvent("SelectedObjectsChanged").RemoveEventHandler(grid, Delegate.CreateDelegate(typeof(EventHandler), f, handler));
        // a window that nobody expects is printed and closed, or it would wait forever
        var timer = new Timer { Interval = 60 };
        timer.Tick += (s, e) =>
        {
            var w = Application.OpenForms.Cast<Form>().LastOrDefault(x => x != f && x.Visible && !done.Contains(x));
            if (w == null) return;
            done.Add(w);
            Console.WriteLine("window: " + w.GetType().Name + " | " + w.Text + " | " + Short(string.Join(" ", All(w).OfType<Label>().Select(x => x.Text)).Replace("\n", " ")));
            w.BeginInvoke((Action)(() => { w.DialogResult = DialogResult.Cancel; w.Close(); }));
        };
        timer.Start(); watcher = timer;
        f.StartPosition = FormStartPosition.Manual; f.Location = new Point(0, 0);
        f.Show(); Wait(600);
        f.WindowState = FormWindowState.Normal; f.Bounds = new Rectangle(0, 0, 1600, 900); Wait(400);
    }
    static string Short(string s) { return s.Length > 200 ? s.Substring(0, 200) + "..." : s; }
    static Timer watcher;
    static int bad;
    static void Ok(bool good, string what) { Console.WriteLine((good ? "ok    " : "FAIL  ") + what); if (!good) bad++; }

    static string folder, prefix;

    static void Save(string name, Rectangle area)
    {
        using (var b = new Bitmap(area.Width, area.Height))
        {
            using (var g = Graphics.FromImage(b)) g.CopyFromScreen(area.Location, Point.Empty, b.Size);
            b.Save(Path.Combine(folder, prefix + name + ".png"));
        }
    }

    static void Window(string name, Func<Form> make)
    {
        try
        {
            using (Form w = make())
            {
                done.Add(w);
                w.StartPosition = FormStartPosition.Manual; w.Location = new Point(4, 4);
                if (Globals.DarkMode && (w is OptionsForm || w is SelectRoomForm || w is AddNewObjForm)) DarkMode.Apply(w); // the main window does this for them
                w.Show(); w.BringToFront(); Wait(400);
                Save(name, w.Bounds);
                if (w is OptionsForm)
                {
                    ListBox pages = All(w).OfType<ListBox>().First(l => l.Name == "listBoxSections");
                    for (int i = 1; i < pages.Items.Count; i++) { pages.SelectedIndex = i; Wait(200); Save(name + i, w.Bounds); }
                }
                MethodInfo page = w is WelcomeWizardForm ? w.GetType().GetMethods(BF).FirstOrDefault(m => m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(int) && (m.Name == "ShowPage" || m.Name == "GoToPage" || m.Name == "ShowStep")) : null;
                if (page != null) for (int i = 1; i < 9; i++) { page.Invoke(w, new object[] { i }); Wait(200); Save(name + i, w.Bounds); }
                w.Close();
            }
        }
        catch (Exception e) { Console.WriteLine("could not show " + name + ": " + (e.InnerException ?? e).Message); }
    }

    [STAThread]
    static int Main(string[] a)
    {
        folder = a[0]; prefix = a[1] + "_" + a[2] + "_";
        Start(a[1], a[2]);
        foreach (string file in a.Skip(3)) Ok(Open(file), "open " + Path.GetFileName(file));
        Wait(1500);
        Save("main", f.Bounds);
        foreach (ToolStripMenuItem menu in All(f).OfType<MenuStrip>().First().Items.OfType<ToolStripMenuItem>().Where(m => m.Available && m.DropDownItems.Count > 0).ToArray())
        {
            menu.ShowDropDown(); Wait(250);
            Save("menu_" + menu.Name.Replace("toolStripMenuItem", ""), new Rectangle(0, 0, 1600, 1000));
            menu.HideDropDown(); Wait(80);
        }
        Window("options", () => new OptionsForm());
        Window("wizard", () => new WelcomeWizardForm());
        Window("select_room", () => new SelectRoomForm());
        Window("shortcuts", () => new ShortcutsForm());
        Window("credits", () => new CreditsForm());
        Window("add_object", () => new AddNewObjForm());
        // add a new window here
        Console.WriteLine("done, " + bad + " problem(s)");
        Environment.Exit(bad == 0 ? 0 : 1);
        return 0;
    }
}
