using System;
using System.Collections.Generic;
using System.Globalization;

namespace TbhCompanion
{
    // UI language table (English / Simplified Chinese). Keys are semantic and
    // shared by the settings window, tray menu, and status messages. The chosen
    // language persists in AppSettings and falls back to the Windows UI language
    // on first run.
    static class Loc
    {
        public const string En = "en";
        public const string Zh = "zh";

        public static readonly string[] LanguageCodes = { En, Zh };
        public static readonly string[] LanguageNames = { "English", "简体中文" };

        static string _lang;
        static bool _loaded;

        // Raised after the language changes so open windows/tray menus can refresh.
        public static event Action Changed;

        public static string Current
        {
            get
            {
                EnsureLoaded();
                return _lang;
            }
        }

        public static bool IsZh { get { return Current == Zh; } }

        // Loads the persisted choice (or the system default) on first use.
        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _lang = Normalize(AppSettings.Language);
            if (_lang == null)
                _lang = SystemDefault();
        }

        static string SystemDefault()
        {
            try
            {
                if (CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                    return Zh;
            }
            catch { }
            return En;
        }

        static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            string c = code.Trim().ToLowerInvariant();
            if (c == Zh || c.StartsWith("zh-", StringComparison.Ordinal)) return Zh;
            if (c == En || c.StartsWith("en-", StringComparison.Ordinal)) return En;
            return null;
        }

        // Persists the language and notifies listeners. Invalid codes are ignored.
        public static void SetLanguage(string code)
        {
            string norm = Normalize(code);
            if (norm == null) return;
            EnsureLoaded();
            if (norm == _lang) return;
            _lang = norm;
            AppSettings.Language = norm;
            var h = Changed;
            if (h != null) { try { h(); } catch { } }
        }

        // Session-only override (used by --lang); does not write settings.
        public static void OverrideLanguage(string code)
        {
            string norm = Normalize(code);
            if (norm == null) return;
            _loaded = true;
            _lang = norm;
        }

        public static string T(string key)
        {
            EnsureLoaded();
            var table = _lang == Zh ? ZhStrings : EnStrings;
            string s;
            if (table.TryGetValue(key, out s)) return s;
            if (EnStrings.TryGetValue(key, out s)) return s;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string fmt = T(key);
            if (args == null || args.Length == 0) return fmt;
            try { return string.Format(CultureInfo.InvariantCulture, fmt, args); }
            catch { return fmt; }
        }

        static readonly Dictionary<string, string> EnStrings = new Dictionary<string, string>
        {
            // ---- settings window: sections & rows ----
            { "general", "General" },
            { "general.start_with_windows", "Start with Windows" },
            { "general.language", "Language" },

            { "discord.section", "Discord Presence" },
            { "discord.show_stage", "Show stage on Discord" },

            { "restart.section", "Scheduled Restart" },
            { "restart.enabled", "Restart after uptime" },
            { "restart.limit", "Uptime limit" },
            { "unit.days", "days" },
            { "unit.sec", "sec" },
            { "unit.min", "min" },

            { "mods.section", "Enable Mods" },
            { "mods.auto_loop", "Auto Loop" },
            { "mods.pause_mouse", "Pause on mouse" },
            { "mods.resume_after", "Resume after" },
            { "mods.show_console", "Show BepInEx console" },
            { "mods.cycle_interval", "Cycle interval" },

            { "alchemy.section", "Alchemy" },
            { "common.enabled", "Enabled" },
            { "alchemy.melt_below", "Melt below level" },
            { "alchemy.max_rarity", "Max rarity" },

            { "offering.section", "Offering" },
            { "offering.max_per_cycle", "Max per cycle" },

            { "corrosion.section", "Corrosion" },
            { "corrosion.max_per_cycle", "Max per cycle" },

            { "stash.section", "Auto Stash" },
            { "stash.tabs", "Stash tabs (1-5)" },

            { "chests.section", "Chests" },
            { "chests.open", "Open chests" },

            { "runes.section", "Runes" },
            { "runes.upgrade", "Upgrade runes" },

            { "soulstone.section", "Soulstones" },
            { "soulstone.spend", "Spend on Act Bosses" },
            { "soulstone.tiers", "Tiers" },
            { "soulstone.runs_per_cycle", "Runs per cycle" },

            { "synth.section", "Synthesis" },
            { "synth.enable", "Synthesize items" },
            { "synth.types", "Types" },
            { "synth.equip_max", "Equipment max" },
            { "synth.mat_max", "Materials max" },
            { "synth.acc_max", "Accessories max" },
            { "synth.target_level", "Target level" },

            // ---- rarity / recipe / tile labels ----
            { "grade.0", "Common" },
            { "grade.1", "Uncommon" },
            { "grade.2", "Rare" },
            { "grade.3", "Legendary" },
            { "grade.4", "Immortal" },
            { "grade.5", "Arcana" },
            { "grade.6", "Beyond" },
            { "grade.7", "Celestial" },
            { "grade.8", "Divine" },
            { "grade.9", "Cosmic" },

            { "recipe.max", "Max" },

            { "type.equipment", "Equipment" },
            { "type.materials", "Materials" },
            { "type.accessories", "Accessories" },

            { "tier.normal", "Normal" },
            { "tier.nightmare", "Nightmare" },
            { "tier.hell", "Hell" },
            { "tier.torment", "Torment" },

            // ---- side rail / live status ----
            { "side.presence", "Presence" },
            { "side.loop", "Loop" },
            { "version.head", "Version" },
            { "version.checking", "checking for updates..." },

            { "state.off", "Off" },
            { "state.on", "On" },
            { "state.live", "Live" },
            { "state.offline", "Offline" },
            { "state.disabled", "Disabled" },
            { "state.waiting", "Waiting for game" },
            { "state.paused", "Paused" },

            { "btn.launch", "Launch game" },
            { "btn.running", "Running" },
            { "btn.launching", "Launching…" },
            { "btn.install_mods", "Install mods" },
            { "btn.remove_mods", "Remove mods" },
            { "btn.installing", "Installing…" },
            { "btn.removing", "Removing…" },
            { "btn.save", "Save" },
            { "btn.working", "Working…" },

            // ---- loop detail line ----
            { "loop.cycles", "{0} cycles" },
            { "loop.chests", "{0} chests" },
            { "loop.runes", "{0} runes" },
            { "loop.boss_runs", "{0} boss runs" },
            { "loop.offerings", "{0} offerings" },
            { "loop.corroded", "{0} corroded" },
            { "loop.stashed", "{0} stashed" },
            { "loop.every_min", "every {0} min" },
            { "loop.chests_only", "chests" },
            { "loop.runes_only", "runes" },
            { "loop.offering_only", "offering" },
            { "loop.corrosion_only", "corrosion" },
            { "loop.stash_only", "stash" },
            { "loop.not_started", "not started" },
            { "loop.game_not_running", "game not running" },
            { "loop.status_error", "status error" },

            // ---- settings save notes ----
            { "note.start_game_first", "start the game once to create settings" },
            { "note.saved_console_restart", "saved — console change needs a game restart" },
            { "note.saved_live", "saved — applies in-game within ~10s" },
            { "note.saved_restart_pending", "saved — restart the game to apply (plugin update pending)" },
            { "note.config_unreadable", "config unreadable: {0}" },
            { "note.save_failed", "save failed: {0}" },

            // ---- mod setup / removal dialogs ----
            { "setup.install_title", "Install mods" },
            { "setup.install_body",
              "This will install mods by:\n\n" +
              "  - backing up your save file\n" +
              "  - downloading BepInEx (the mod loader, ~35 MB)\n" +
              "  - installing it into the TaskBarHero folder\n\n" +
              "The presence feature is unaffected. Continue?" },
            { "setup.remove_title", "Remove mods" },
            { "setup.remove_body",
              "This will remove mods by deleting BepInEx from the TaskBarHero folder.\n\n" +
              "Your save and Discord presence are unaffected. Continue?" },
            { "setup.err_no_game_dir",
              "Couldn't find the TaskBarHero folder.\n\nStart the game once so it can be located, then try again." },
            { "setup.err_close_game", "Please close TaskBarHero first, then try again." },

            // ---- self-update UI ----
            { "noun.mods", "Mods" },
            { "noun.mods.lower", "mods" },
            { "noun.companion", "Companion" },
            { "noun.companion.lower", "companion" },
            { "update.button_mods", "Update mods" },
            { "update.button_companion", "Update companion" },
            { "update.working", "working..." },
            { "update.plugin_running",
              "TaskBarHero is running, so the in-game plugin is refreshed once you close the game.\n\n" },
            { "update.plugin_after_restart",
              "The in-game plugin is redeployed automatically after the restart.\n\n" },
            { "update.confirm_body",
              "Update the companion to {0} for game v{1}?\n\n" +
              "  - downloads {0} from GitHub\n" +
              "  - replaces this app and restarts it\n\n" +
              "{2}Your save and settings are unaffected. Continue?" },
            { "update.last_failed", "Last update could not replace the app." },
            { "update.failed_marker_permissions", "Last update could not replace the app - check folder permissions." },

            // ---- self-update status / progress ----
            { "update.game_not_found", "game not found — start TaskBarHero once" },
            { "update.game_unreadable", "game version unreadable" },
            { "update.mods_unknown", "{0} version unknown (dev build) — game v{1}" },
            { "update.matched", "{0} matched (v{1} ↔ game v{2})" },
            { "update.ahead", "{0} v{1} newer than game v{2}" },
            { "update.check_failed", "Update check failed (retrying): {0}" },
            { "update.waiting_release", "Waiting for release v{0} (game v{1})" },
            { "update.available", "Update available: game v{0} → release {1}" },
            { "update.no_asset", "Release {0} has no {1} asset yet" },
            { "update.nothing", "Nothing to update." },
            { "update.refuse_location", "Refusing an update from an unexpected location." },
            { "update.cannot_in_place", "Cannot update in place: {0}. Move the app to a writable folder." },
            { "update.downloading", "Downloading {0}..." },
            { "update.incomplete", "Download looks incomplete — please try again." },
            { "update.restarting", "Restarting to finish the update..." },
            { "update.failed", "Update failed: {0}" },
            { "update.updater_start_failed", "Could not start the updater: {0}" },
            { "update.unknown_error", "unknown error" },
            { "update.folder_missing", "app folder not found" },

            // ---- BepInEx setup progress ----
            { "bep.downloading", "Downloading BepInEx (~35 MB)..." },
            { "bep.installing", "Installing into the game folder..." },
            { "bep.already", "BepInEx is already installed." },
            { "bep.incomplete", "Install finished but files look incomplete - please try again." },
            { "bep.done", "Done. Start TaskBarHero once to finish setup, then open the Cube panel." },
            { "bep.setup_failed", "Setup failed: {0}" },
            { "bep.nothing_remove", "Nothing to remove — BepInEx is not installed." },
            { "bep.removing", "Removing BepInEx..." },
            { "bep.cleanup_unfinished", "Cleanup unfinished — close TaskBarHero and retry." },
            { "bep.done_removed", "Done. Mods removed. Presence still works." },
            { "bep.cleanup_failed", "Cleanup failed: {0}" },
            { "bep.removed", "Removed {0}" },
            { "bep.remove_failed", "Could not remove {0}: {1}" },
            { "bep.backup_saved", "Backed up your save to {0}" },
            { "bep.backup_failed", "(Could not back up the save automatically: {0})" },

            // ---- plugin deploy ----
            { "deploy.no_game", "autosynth: game folder not found, skipped" },
            { "deploy.no_bepinex", "autosynth: BepInEx not installed in {0}, skipped (see autosynth/README.md)" },
            { "deploy.no_dll", "autosynth: plugin dll not bundled, skipped" },
            { "deploy.deployed", "autosynth: plugin deployed to {0} (active after next game start)" },
            { "deploy.pending", "autosynth: plugin update pending (game is running)" },
            { "deploy.skipped", "autosynth: deploy skipped: {0}" },
            { "deploy.console_hidden", "autosynth: BepInEx console hidden by default (change it in Status & Settings)" },

            // ---- tray + engine status ----
            { "tray.starting", "Starting..." },
            { "tray.enable_presence", "Enable presence" },
            { "tray.status_settings", "Status && Settings..." },
            { "tray.quit", "Quit" },

            { "engine.starting", "starting..." },
            { "engine.client_waiting", "client id {0} - waiting for game" },
            { "engine.waiting_game", "waiting for TaskBarHero..." },
            { "engine.attached", "attached (PID {0}) - resolving..." },
            { "engine.not_ready", "not ready ({0}) - retry 10s" },
            { "engine.discord_not_running", "Discord not running - will retry" },
            { "engine.discord_lost", "Discord lost ({0}) - reconnecting" },
            { "engine.game_closed", "game closed - waiting for restart..." },

            { "scan.cache_hit", "address cache hit - no scan needed" },
            { "scan.tables_cached", "tables cached - scanning live objects only (~30s)..." },
            { "scan.full", "first run for this game build - full memory scan (~90s)..." },
            { "scan.no_live_statics", "live stage statics not found - stage falls back to save data" },

            { "restart.log_scheduled", "scheduled restart after {0} day(s) — closing TaskBarHero..." },
            { "restart.log_close_failed", "scheduled restart: could not close the game" },
            { "restart.log_relaunch_failed", "scheduled restart: game closed, but relaunch failed" },
            { "restart.log_steam", "scheduled restart: launching via Steam..." },
            { "restart.log_steam_failed", "scheduled restart: Steam didn't start the game — trying exe..." },
            { "restart.log_launching", "scheduled restart: launching TaskBarHero..." },
        };

        static readonly Dictionary<string, string> ZhStrings = new Dictionary<string, string>
        {
            // ---- 设置窗口：分区与行 ----
            { "general", "通用" },
            { "general.start_with_windows", "开机自启" },
            { "general.language", "语言" },

            { "discord.section", "Discord 状态" },
            { "discord.show_stage", "在 Discord 显示关卡" },

            { "restart.section", "定时重启" },
            { "restart.enabled", "运行超时后重启" },
            { "restart.limit", "运行上限" },
            { "unit.days", "天" },
            { "unit.sec", "秒" },
            { "unit.min", "分钟" },

            { "mods.section", "启用 Mod" },
            { "mods.auto_loop", "自动循环" },
            { "mods.pause_mouse", "鼠标操作时暂停" },
            { "mods.resume_after", "恢复等待" },
            { "mods.show_console", "显示 BepInEx 控制台" },
            { "mods.cycle_interval", "循环间隔" },

            { "alchemy.section", "炼金术" },
            { "common.enabled", "启用" },
            { "alchemy.melt_below", "分解低于等级" },
            { "alchemy.max_rarity", "最高品质" },

            { "offering.section", "供奉" },
            { "offering.max_per_cycle", "每轮上限" },

            { "corrosion.section", "腐蚀" },
            { "corrosion.max_per_cycle", "每轮上限" },

            { "stash.section", "自动存仓" },
            { "stash.tabs", "存仓页数（1-5）" },

            { "chests.section", "宝箱" },
            { "chests.open", "自动开启宝箱" },

            { "runes.section", "符文" },
            { "runes.upgrade", "自动升级符文" },

            { "soulstone.section", "灵魂石" },
            { "soulstone.spend", "消耗于章节首领" },
            { "soulstone.tiers", "难度层级" },
            { "soulstone.runs_per_cycle", "每轮次数" },

            { "synth.section", "合成" },
            { "synth.enable", "自动合成" },
            { "synth.types", "类型" },
            { "synth.equip_max", "装备上限" },
            { "synth.mat_max", "材料上限" },
            { "synth.acc_max", "饰品上限" },
            { "synth.target_level", "目标等级" },

            // ---- 稀有度 / 配方 / 类型标签 ----
            { "grade.0", "普通" },
            { "grade.1", "罕见" },
            { "grade.2", "稀有" },
            { "grade.3", "传奇" },
            { "grade.4", "不朽" },
            { "grade.5", "至宝" },
            { "grade.6", "超凡" },
            { "grade.7", "天界" },
            { "grade.8", "神圣" },
            { "grade.9", "宇宙" },

            { "recipe.max", "最高" },

            { "type.equipment", "装备" },
            { "type.materials", "材料" },
            { "type.accessories", "饰品" },

            { "tier.normal", "普通" },
            { "tier.nightmare", "噩梦" },
            { "tier.hell", "地狱" },
            { "tier.torment", "折磨" },

            // ---- 侧栏 / 实时状态 ----
            { "side.presence", "在线状态" },
            { "side.loop", "循环" },
            { "version.head", "版本" },
            { "version.checking", "正在检查更新…" },

            { "state.off", "关闭" },
            { "state.on", "开启" },
            { "state.live", "在线" },
            { "state.offline", "离线" },
            { "state.disabled", "已禁用" },
            { "state.waiting", "等待游戏" },
            { "state.paused", "已暂停" },

            { "btn.launch", "启动游戏" },
            { "btn.running", "运行中" },
            { "btn.launching", "启动中…" },
            { "btn.install_mods", "安装 Mod" },
            { "btn.remove_mods", "移除 Mod" },
            { "btn.installing", "正在安装…" },
            { "btn.removing", "正在移除…" },
            { "btn.save", "保存" },
            { "btn.working", "处理中…" },

            // ---- 循环详情 ----
            { "loop.cycles", "{0} 轮" },
            { "loop.chests", "{0} 个宝箱" },
            { "loop.runes", "{0} 个符文" },
            { "loop.boss_runs", "{0} 次首领" },
            { "loop.offerings", "{0} 次献祭" },
            { "loop.corroded", "{0} 个腐蚀" },
            { "loop.stashed", "{0} 件入库" },
            { "loop.every_min", "每 {0} 分钟" },
            { "loop.chests_only", "宝箱" },
            { "loop.runes_only", "符文" },
            { "loop.offering_only", "供奉" },
            { "loop.corrosion_only", "腐蚀" },
            { "loop.stash_only", "存仓" },
            { "loop.not_started", "未开始" },
            { "loop.game_not_running", "游戏未运行" },
            { "loop.status_error", "状态读取失败" },

            // ---- 保存提示 ----
            { "note.start_game_first", "请先启动一次游戏以创建设置" },
            { "note.saved_console_restart", "已保存 — 控制台设置需重启游戏生效" },
            { "note.saved_live", "已保存 — 约 10 秒内游戏内生效" },
            { "note.saved_restart_pending", "已保存 — 需重启游戏生效（插件更新待部署）" },
            { "note.config_unreadable", "配置无法读取：{0}" },
            { "note.save_failed", "保存失败：{0}" },

            // ---- 安装 / 移除 Mod 对话框 ----
            { "setup.install_title", "安装 Mod" },
            { "setup.install_body",
              "安装 Mod 将会：\n\n" +
              "  - 备份你的存档文件\n" +
              "  - 下载 BepInEx（Mod 加载器，约 35 MB）\n" +
              "  - 将其安装到 TaskBarHero 目录\n\n" +
              "在线状态功能不受影响。是否继续？" },
            { "setup.remove_title", "移除 Mod" },
            { "setup.remove_body",
              "移除 Mod 将会从 TaskBarHero 目录删除 BepInEx。\n\n" +
              "你的存档与 Discord 状态不受影响。是否继续？" },
            { "setup.err_no_game_dir",
              "找不到 TaskBarHero 文件夹。\n\n请先启动一次游戏以便定位，然后重试。" },
            { "setup.err_close_game", "请先关闭 TaskBarHero，然后重试。" },

            // ---- 自动更新界面 ----
            { "noun.mods", "Mod" },
            { "noun.mods.lower", "Mod" },
            { "noun.companion", "程序" },
            { "noun.companion.lower", "程序" },
            { "update.button_mods", "更新 Mod" },
            { "update.button_companion", "更新程序" },
            { "update.working", "处理中…" },
            { "update.plugin_running",
              "TaskBarHero 正在运行，关闭游戏后将刷新游戏内插件。\n\n" },
            { "update.plugin_after_restart",
              "重启后会自动重新部署游戏内插件。\n\n" },
            { "update.confirm_body",
              "将程序更新到 {0}（对应游戏 v{1}）？\n\n" +
              "  - 从 GitHub 下载 {0}\n" +
              "  - 替换当前程序并重新启动\n\n" +
              "{2}你的存档和设置不受影响。是否继续？" },
            { "update.last_failed", "上次更新未能替换程序。" },
            { "update.failed_marker_permissions", "上次更新未能替换程序 - 请检查文件夹权限。" },

            // ---- 自动更新状态 / 进度 ----
            { "update.game_not_found", "未找到游戏 — 请启动一次 TaskBarHero" },
            { "update.game_unreadable", "无法读取游戏版本" },
            { "update.mods_unknown", "{0} 版本未知（开发版）— 游戏 v{1}" },
            { "update.matched", "{0} 已匹配（v{1} ↔ 游戏 v{2}）" },
            { "update.ahead", "{0} v{1} 比游戏 v{2} 更新" },
            { "update.check_failed", "更新检查失败（将重试）：{0}" },
            { "update.waiting_release", "等待发布 v{0}（游戏 v{1}）" },
            { "update.available", "有可用更新：游戏 v{0} → 发布 {1}" },
            { "update.no_asset", "发布 {0} 尚无 {1} 附件" },
            { "update.nothing", "没有可用的更新。" },
            { "update.refuse_location", "拒绝从非预期位置进行更新。" },
            { "update.cannot_in_place", "无法就地更新：{0}。请将程序移至可写目录。" },
            { "update.downloading", "正在下载 {0}..." },
            { "update.incomplete", "下载似乎不完整 — 请重试。" },
            { "update.restarting", "正在重启以完成更新..." },
            { "update.failed", "更新失败：{0}" },
            { "update.updater_start_failed", "无法启动更新程序：{0}" },
            { "update.unknown_error", "未知错误" },
            { "update.folder_missing", "未找到程序目录" },

            // ---- BepInEx 安装进度 ----
            { "bep.downloading", "正在下载 BepInEx（约 35 MB）..." },
            { "bep.installing", "正在安装到游戏目录..." },
            { "bep.already", "BepInEx 已安装。" },
            { "bep.incomplete", "安装完成但文件似乎不完整 - 请重试。" },
            { "bep.done", "完成。请启动一次 TaskBarHero 以完成初始化，然后打开魔方面板。" },
            { "bep.setup_failed", "安装失败：{0}" },
            { "bep.nothing_remove", "无需移除 — 尚未安装 BepInEx。" },
            { "bep.removing", "正在移除 BepInEx..." },
            { "bep.cleanup_unfinished", "清理未完成 — 请关闭 TaskBarHero 后重试。" },
            { "bep.done_removed", "完成。Mod 已移除，在线状态仍可用。" },
            { "bep.cleanup_failed", "清理失败：{0}" },
            { "bep.removed", "已移除 {0}" },
            { "bep.remove_failed", "无法移除 {0}：{1}" },
            { "bep.backup_saved", "已备份存档至 {0}" },
            { "bep.backup_failed", "（无法自动备份存档：{0}）" },

            // ---- 插件部署 ----
            { "deploy.no_game", "autosynth: 未找到游戏目录，已跳过" },
            { "deploy.no_bepinex", "autosynth: 游戏目录 {0} 未安装 BepInEx，已跳过（见 autosynth/README.md）" },
            { "deploy.no_dll", "autosynth: 未内置插件 DLL，已跳过" },
            { "deploy.deployed", "autosynth: 插件已部署至 {0}（下次启动游戏后生效）" },
            { "deploy.pending", "autosynth: 插件更新待部署（游戏正在运行）" },
            { "deploy.skipped", "autosynth: 部署跳过：{0}" },
            { "deploy.console_hidden", "autosynth: 默认隐藏 BepInEx 控制台（可在状态与设置中修改）" },

            // ---- 托盘 + 引擎状态 ----
            { "tray.starting", "启动中…" },
            { "tray.enable_presence", "启用在线状态" },
            { "tray.status_settings", "状态 && 设置..." },
            { "tray.quit", "退出" },

            { "engine.starting", "启动中…" },
            { "engine.client_waiting", "客户端 ID {0} - 等待游戏" },
            { "engine.waiting_game", "等待 TaskBarHero..." },
            { "engine.attached", "已附加（PID {0}）- 正在解析..." },
            { "engine.not_ready", "尚未就绪（{0}）- 10 秒后重试" },
            { "engine.discord_not_running", "Discord 未运行 - 稍后重试" },
            { "engine.discord_lost", "Discord 连接断开（{0}）- 正在重连" },
            { "engine.game_closed", "游戏已关闭 - 等待重新启动..." },

            { "scan.cache_hit", "命中地址缓存 - 无需扫描" },
            { "scan.tables_cached", "数据表已缓存 - 仅扫描实时对象（约 30 秒）..." },
            { "scan.full", "该游戏版本首次运行 - 完整内存扫描（约 90 秒）..." },
            { "scan.no_live_statics", "未找到实时关卡静态数据 - 关卡改用存档数据" },

            { "restart.log_scheduled", "计划重启：已运行 {0} 天 — 正在关闭 TaskBarHero..." },
            { "restart.log_close_failed", "计划重启：无法关闭游戏" },
            { "restart.log_relaunch_failed", "计划重启：游戏已关闭，但重新启动失败" },
            { "restart.log_steam", "计划重启：正在通过 Steam 启动..." },
            { "restart.log_steam_failed", "计划重启：Steam 未能启动游戏 — 尝试直接运行 exe..." },
            { "restart.log_launching", "计划重启：正在启动 TaskBarHero..." },
        };
    }
}
