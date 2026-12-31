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

// bash run_test.sh tests/Example.cs <game file>
// Opens the file, saves it, and compares the bytes. Copy this file for a new test (then run build.py --test again).
static class Example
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

    [STAThread]
    static int Main(string[] a)
    {
        Start("English", "Dark");
        TreeView tree = All(f).OfType<TreeView>().First();
        int before = tree.GetNodeCount(true);
        if (a.Length > 0)
        {
            string type = Path.GetExtension(a[0]).TrimStart('.').ToUpperInvariant();
            Ok(Open(a[0]), "open " + a[0]);
            Wait(500);
            Console.WriteLine((tree.GetNodeCount(true) - before) + " rows in the tree");
            MethodInfo save = typeof(FileManager).GetMethods(BF).FirstOrDefault(m => m.Name == "SaveFile" + type);
            if (save == null || save.GetParameters().Length != 1) Console.WriteLine("no simple FileManager.SaveFile" + type + "(...): " + string.Join(", ", typeof(FileManager).GetMethods(BF).Where(m => m.Name.StartsWith("Save")).Select(m => m.Name)));
            else
            {
                string copy = Path.GetTempFileName();
                Type t = save.GetParameters()[0].ParameterType;
                using (FileStream s = File.Create(copy)) save.Invoke(null, new object[] { s });
                Ok(File.ReadAllBytes(a[0]).SequenceEqual(File.ReadAllBytes(copy)), "saved without a change = the same bytes");
            }
        }
        Console.WriteLine("done, " + bad + " problem(s)");
        Environment.Exit(bad == 0 ? 0 : 1);
        return 0;
    }
}
