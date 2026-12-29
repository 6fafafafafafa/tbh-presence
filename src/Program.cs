using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace TbhCompanion
{
    static class Program
    {
        const string GAME = "TaskBarHero";
        const string DEFAULT_CLIENT_ID = "1522386796078432429";

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern bool FreeConsole();
        const int ATTACH_PARENT_PROCESS = -1;

        static string CachePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "tbh-companion", "cache.txt");
        }

        [STAThread]
        static int Main(string[] argv)
        {
            bool once = false, noCache = false, console = false;
            int interval = 5;
            string clientId = DEFAULT_CLIENT_ID;

            for (int i = 0; i < argv.Length; i++)
            {
                switch (argv[i])
                {
                    case "--shot":  // dev: render the settings window to a PNG and exit
                        try { SetProcessDPIAware(); } catch { }
                        Application.EnableVisualStyles();
                        string shotPath = argv[++i];
                        var form = new StatusForm(
                            delegate { return "Act 3 - Stage 5  (HELL, Lv 74)  |  Ranger Lv80"; },
                            delegate { return true; },
                            delegate { return "Connected"; },
                            delegate { return true; },
                            delegate { });
                        form.ShowInTaskbar = false;
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new System.Drawing.Point(-3000, -3000);
                        form.Show();
                        for (int k = 0; k < 8; k++) { Application.DoEvents(); System.Threading.Thread.Sleep(60); }
                        form.PrepareDocsShot();
                        Application.DoEvents();
                        var bmp = new System.Drawing.Bitmap(form.Width, form.Height);
                        form.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, form.Width, form.Height));
                        bmp.Save(shotPath);
                        form.Close();
                        return 0;
                    case "--once": once = true; break;
                    case "--selftest-lang":  // dev: exercise the language-switch rebuild path and exit
                        return RunLanguageSelfTest(argv[++i]);
                    case "--console": console = true; break;
                    case "--no-cache": noCache = true; break;
                    case "--interval": interval = int.Parse(argv[++i]); break;
                    case "--client-id": clientId = argv[++i]; break;
                    case "--lang":
                        if (i + 1 >= argv.Length) { EnsureConsole(); Console.Error.WriteLine("--lang needs en or zh"); return 2; }
                        Loc.OverrideLanguage(argv[++i]);
                        break;
                    case "-h":
                    case "--help":
                        return ShowHelp();
                    default:
                        EnsureConsole();
                        Console.Error.WriteLine("unknown argument: " + argv[i]);
                        return 2;
                }
            }
            if (interval < 1) interval = 1;

            if (once) return RunOnce(noCache);

            // One presence at a time: two would fight over Discord.
            bool createdNew;
            using (var mutex = new System.Threading.Mutex(true, "TbhCompanion.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    EnsureConsole();
                    Console.Error.WriteLine("TbhCompanion is already running (see the system tray).");
                    return 1;
                }
                if (console) return RunConsole(noCache, interval, clientId);
                return RunTray(noCache, interval, clientId);
            }
        }

        // Attach to the parent console (when launched from a terminal) or allocate
        // one, so console modes can print even though the exe is a Windows-subsystem app.
        static void EnsureConsole()
        {
            if (!AttachConsole(ATTACH_PARENT_PROCESS)) AllocConsole();
        }

        static int ShowHelp()
        {
            EnsureConsole();
            Console.WriteLine("TbhCompanion - TaskBarHero Discord Rich Presence (read-only memory reader)");
            Console.WriteLine();
            Console.WriteLine("  TbhCompanion.exe                 run in the system tray (no window)");
            Console.WriteLine("  TbhCompanion.exe --console       run in the console with live logging");
            Console.WriteLine("  TbhCompanion.exe --once          print one state reading as JSON and exit");
            Console.WriteLine();
            Console.WriteLine("  --interval <sec>                poll interval (default 5)");
            Console.WriteLine("  --client-id <id>                Discord application id");
            Console.WriteLine("  --no-cache                      ignore the address cache, full rescan");
            Console.WriteLine("  --lang <en|zh>                  UI language for this run (not saved)");
            return 0;
        }

        // ---- dev: language-switch self-test ----

        static IEnumerable<Control> Walk(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (Control g in Walk(c)) yield return g;
            }
        }

        static FlatDrop FindLanguageDrop(Control root)
        {
            foreach (Control c in Walk(root))
            {
                var d = c as FlatDrop;
                if (d != null && d.Items.Length == Loc.LanguageCodes.Length &&
                    d.Items.Length > 0 && d.Items[0] == Loc.LanguageNames[0]) return d;
            }
            return null;
        }

        // Opens the dropdown like a mouse click does, then clicks the item, so the
        // real event order (menu click -> SelectedIndexChanged -> language change
        // -> deferred rebuild) is exercised.
        static void ClickLanguageItem(FlatDrop drop, int index)
        {
            var t = typeof(FlatDrop);
            t.GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(drop, new object[] { EventArgs.Empty });
            var menu = t.GetField("_menu", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(drop) as ContextMenuStrip;
            if (menu == null) throw new Exception("language menu was not opened");
            menu.Items[index].PerformClick();
        }

        static void Pump(int rounds)
        {
            for (int k = 0; k < rounds; k++) { Application.DoEvents(); System.Threading.Thread.Sleep(25); }
        }

        static string ToggleVector(Control root)
        {
            return string.Join(",", Walk(root).OfType<Toggle>().Select(x => x.Checked ? "1" : "0").ToArray());
        }

        static string TileVector(Control root)
        {
            return string.Join(",", Walk(root).OfType<TypeTile>().Select(x => x.Selected ? "1" : "0").ToArray());
        }

        static int RunLanguageSelfTest(string outPath)
        {
            var log = new List<string>();
            bool ok = true;
            Action<string, bool> check = delegate(string name, bool pass)
            {
                log.Add((pass ? "PASS " : "FAIL ") + name);
                if (!pass) ok = false;
            };
            string savedLang = AppSettings.Language;
            try
            {
                Application.EnableVisualStyles();
                var form = new StatusForm(
                    delegate { return "Act 3 - Stage 5  (HELL, Lv 74)  |  Ranger Lv80"; },
                    delegate { return true; },
                    delegate { return "Connected"; },
                    delegate { return true; },
                    delegate { });
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new System.Drawing.Point(-3000, -3000);
                form.Show();
                Pump(8);

                int enabled0 = Walk(form).Count(c => c.Enabled);
                string toggle0 = ToggleVector(form);
                // Unsaved edit: flip one synthesis-type tile (only persisted on Save).
                // The presence-only build has no mods section, so there is none.
                TypeTile tile = Walk(form).OfType<TypeTile>().FirstOrDefault(x => x.Enabled);
                log.Add("INFO unsaved tile edit " + (tile != null ? "performed" : "skipped (presence-only build)"));
                if (tile != null) tile.Selected = !tile.Selected;
                string tileExpected = TileVector(form);

                // Start with the language the window is NOT showing, so the first click
                // actually changes the selection and triggers the rebuild path.
                string first = Loc.Current == "zh" ? "en" : "zh";
                string second = first == "zh" ? "en" : "zh";
                string[] targets = { first, second };
                for (int round = 0; round < targets.Length; round++)
                {
                    string code = targets[round];
                    int idx = Array.IndexOf(Loc.LanguageCodes, code);
                    FlatDrop drop = FindLanguageDrop(form);
                    check("round " + round + ": language dropdown present", drop != null);
                    if (drop == null) break;
                    try { ClickLanguageItem(drop, idx); }
                    catch (Exception ex) { check("round " + round + ": menu click raised no exception (" + ex.Message + ")", false); }
                    Pump(24);

                    check("round " + round + ": language is " + code, Loc.Current == code);
                    check("round " + round + ": old dropdown disposed", drop.IsDisposed);
                    check("round " + round + ": form alive and handle created", !form.IsDisposed && form.IsHandleCreated);
                    FlatDrop now = FindLanguageDrop(form);
                    check("round " + round + ": new dropdown present", now != null && now != drop);
                    check("round " + round + ": dropdown shows " + Loc.LanguageNames[idx],
                        now != null && now.SelectedText == Loc.LanguageNames[idx]);
                    check("round " + round + ": unsaved tile edit preserved",
                        tile == null || TileVector(form) == tileExpected);
                    check("round " + round + ": toggle states preserved", ToggleVector(form) == toggle0);
                    check("round " + round + ": enabled-control count preserved",
                        Walk(form).Count(c => c.Enabled) == enabled0);
                }
                form.Close();
                Pump(4);
            }
            catch (Exception ex)
            {
                log.Add("EXCEPTION " + ex);
                ok = false;
            }
            finally
            {
                try { AppSettings.Language = savedLang; } catch { }
            }
            log.Insert(0, ok ? "SELFTEST PASS" : "SELFTEST FAIL");
            File.WriteAllLines(outPath, log.ToArray());
            return ok ? 0 : 1;
        }

        static int RunOnce(bool noCache)
        {
            EnsureConsole();
            var proc = Process.GetProcessesByName(GAME);
            if (proc.Length == 0) { Console.Error.WriteLine("TaskBarHero is not running."); return 1; }
            using (var mem = new Mem(proc[0].Id))
            {
                var reader = new GameReader(mem, proc[0], CachePath());
                reader.Resolve(noCache, delegate(string m) { Console.Error.WriteLine(m); });
                var st = reader.Read();
                var o = new Dictionary<string, object>();
                o["stageKey"] = st.StageKey;
                o["savedWave"] = st.SavedWave;
                o["maxCompletedStage"] = st.MaxStage;
                if (st.Info != null)
                {
                    o["act"] = st.Info.Act; o["stageNo"] = st.Info.No; o["level"] = st.Info.Level;
                    o["waveAmount"] = st.Info.Waves; o["difficulty"] = st.Info.Diff;
                    o["stageType"] = st.Info.Type; o["nameKey"] = st.Info.NameKey;
                }
                var hs = new List<object>();
                foreach (var h in st.Heroes)
                {
                    var ho = new Dictionary<string, object>();
                    ho["key"] = h.Key; ho["name"] = h.Name; ho["level"] = h.Level;
                    hs.Add(ho);
                }
                o["heroes"] = hs;
                o["petKey"] = st.PetKey;
                o["stageSource"] = st.Source;
                o["label"] = st.Label();
                Console.WriteLine(new JavaScriptSerializer().Serialize(o));
            }
            return 0;
        }

        static int RunConsole(bool noCache, int interval, string clientId)
        {
            EnsureConsole();
            if (Build.Synth)
                AutoSynthDeploy.TryDeploy(delegate(string s)
                {
                    Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s);
                });
            var engine = new PresenceEngine(noCache, interval, clientId, CachePath());
            engine.OnStatus += delegate(string s)
            {
                Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s);
            };
            Console.CancelKeyPress += delegate(object o, ConsoleCancelEventArgs e)
            {
                e.Cancel = true;
                engine.Stop();
            };
            engine.Run();
            return 0;
        }

        static int RunTray(bool noCache, int interval, string clientId)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            if (Build.Synth)
                AutoSynthDeploy.TryDeploy(delegate(string s) { Debug.WriteLine(s); });
            var engine = new PresenceEngine(noCache, interval, clientId, CachePath());
            Application.Run(new TrayApp(engine));
            return 0;
        }
    }
}
