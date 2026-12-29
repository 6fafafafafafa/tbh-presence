using System;
using System.Drawing;
using System.Windows.Forms;

namespace TbhCompanion
{
    // System-tray host: runs the presence loop on a background thread and shows
    // a tray icon with the current status and a Quit option. No console window.
    public class TrayApp : ApplicationContext
    {
        readonly NotifyIcon _icon;
        readonly PresenceEngine _engine;
        readonly System.Threading.Thread _worker;
        readonly ContextMenuStrip _menu;
        readonly ToolStripMenuItem _statusItem, _presenceItem, _openItem, _quitItem;
        string _lastStatus = "starting...";
        StatusForm _form;

        public TrayApp(PresenceEngine engine)
        {
            _engine = engine;

            _menu = new ContextMenuStrip();
            _statusItem = new ToolStripMenuItem("Starting...") { Enabled = false };
            _menu.Items.Add(_statusItem);
            _menu.Items.Add(new ToolStripSeparator());
            _presenceItem = new ToolStripMenuItem("Enable presence") { Checked = _engine.PresenceEnabled, CheckOnClick = true };
            _presenceItem.Click += delegate { _engine.SetPresenceEnabled(_presenceItem.Checked); };
            _menu.Items.Add(_presenceItem);
            // keep the check in sync if it was toggled from the settings window
            _menu.Opening += delegate { _presenceItem.Checked = _engine.PresenceEnabled; };
            _openItem = new ToolStripMenuItem("Status && Settings...");
            _openItem.Click += delegate { OpenForm(); };
            _menu.Items.Add(_openItem);
            _quitItem = new ToolStripMenuItem("Quit");
            _quitItem.Click += delegate { ExitThread(); };
            _menu.Items.Add(_quitItem);
            ApplyLanguage();

            _icon = new NotifyIcon();
            _icon.Icon = LoadIcon();
            _icon.Text = "TBH Companion";   // tooltip (<= 63 chars)
            _icon.Visible = true;
            _icon.ContextMenuStrip = _menu;
            _icon.DoubleClick += delegate { OpenForm(); };

            // engine reports status text -> reflect in tooltip + menu (marshal to UI thread)
            _engine.OnStatus += delegate(string s)
            {
                // Update the shared status unconditionally (the settings window polls
                // it on its own UI thread). The tray menu/tooltip is only refreshed
                // once its handle exists, to avoid a cross-thread handle exception.
                _lastStatus = s;
                try
                {
                    if (_menu.IsDisposed) return;
                    if (_menu.IsHandleCreated)
                        _menu.BeginInvoke((Action)delegate
                        {
                            _statusItem.Text = s;
                            _icon.Text = Truncate("TBH: " + s, 63);
                        });
                    else
                    {
                        _statusItem.Text = s;
                        _icon.Text = Truncate("TBH: " + s, 63);
                    }
                }
                catch { }
            };

            Loc.Changed += ApplyLanguage;

            _worker = new System.Threading.Thread(delegate() { _engine.Run(); });
            _worker.IsBackground = true;
            _worker.Start();

            ThreadExit += delegate { Loc.Changed -= ApplyLanguage; Shutdown(); };
        }

        // Refreshes the tray menu texts for the active UI language.
        void ApplyLanguage()
        {
            if (_menu == null || _menu.IsDisposed) return;
            try
            {
                _statusItem.Text = _lastStatus ?? Loc.T("engine.starting");
                _presenceItem.Text = Loc.T("tray.enable_presence");
                _openItem.Text = Loc.T("tray.status_settings");
                _quitItem.Text = Loc.T("tray.quit");
                if (_icon != null && _lastStatus != null)
                    _icon.Text = Truncate("TBH: " + _lastStatus, 63);
            }
            catch { }
        }

        void OpenForm()
        {
            if (_form == null || _form.IsDisposed)
            {
                _form = new StatusForm(
                    delegate { return _engine.LastStageLabel; },
                    delegate { return _engine.DiscordConnected; },
                    delegate { return _lastStatus; },
                    delegate { return _engine.PresenceEnabled; },
                    delegate(bool on) { _engine.SetPresenceEnabled(on); });
                _form.Show();
            }
            else
            {
                if (_form.WindowState == FormWindowState.Minimized)
                    _form.WindowState = FormWindowState.Normal;
                _form.Activate();
            }
        }

        void Shutdown()
        {
            _engine.Stop();
            try { _worker.Join(3000); } catch { }
            // If a scheduled restart already closed the game, let relaunch finish
            // so Quit cannot leave TaskBarHero dead.
            GameRestart.WaitIdle(60000);
            _icon.Visible = false;
            _icon.Dispose();
        }

        static string Truncate(string s, int max)
        {
            return s != null && s.Length > max ? s.Substring(0, max) : s;
        }

        // The exe's own icon (embedded TBH logo via /win32icon); drawn fallback
        // keeps things working if extraction ever fails.
        static Icon LoadIcon()
        {
            try
            {
                var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) return ico;
            }
            catch { }
            return MakeIcon();
        }

        // Draw a tiny icon at runtime so the exe stays a single self-contained file.
        static Icon MakeIcon()
        {
            using (var bmp = new Bitmap(16, 16))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (var bg = new SolidBrush(Color.FromArgb(88, 101, 242)))   // Discord blurple
                    g.FillRectangle(bg, 2, 2, 12, 12);
                using (var fg = new SolidBrush(Color.White))
                {
                    g.FillRectangle(fg, 4, 9, 2, 3);   // three "hero" bars
                    g.FillRectangle(fg, 7, 6, 2, 6);
                    g.FillRectangle(fg, 10, 8, 2, 4);
                }
                IntPtr h = bmp.GetHicon();
                using (var tmp = Icon.FromHandle(h))
                    return (Icon)tmp.Clone();
            }
        }
    }
}
