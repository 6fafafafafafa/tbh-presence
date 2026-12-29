using System;
using System.Collections.Generic;
using TaskbarHero;
using TaskbarHero.UI;
using UnityEngine;

namespace TbhAutoSynth;

// Owns the Auto Stash phase: open the Stash panel, then walk the tabs the player
// configured — the Material Stash first (when owned), then numbered stash tabs
// 1..MaxStashTabs — and click the game's own "Stash All" (inventory -> stash)
// button on each tab. No item filtering happens here: the game decides what each
// tab accepts, and locked DLC tabs are simply skipped.
internal sealed class StashRunner
{
    internal enum TickResult { InProgress, Done }

    private enum Step { Open, BuildTabs, SelectTab, WaitTab, Transfer, WaitTransfer, Close, WaitClose, Settle, Finished }

    private const int MaxOpenClicks = 3;
    private const int MaxCloseAttempts = 3;
    private const float OpenPollSeconds = 1.5f;

    private Step _step;
    private UI_RemakeStash _stash;
    private readonly List<StashTabButton> _tabs = new List<StashTabButton>();
    private readonly List<string> _tabLabels = new List<string>();
    private int _tabIndex;
    private int _openClicks;
    private int _closeAttempts;
    private float _nextOpenAt;
    private float _phaseEnteredAt;
    private int _slotsBefore = -1;
    private int _stashedThisCycle;

    internal int LastStashed { get; private set; }

    private static float ActionDelay => Math.Max(0.2f, AutoSynthPlugin.AfterStashActionDelay);

    private static float PhaseBudgetSeconds()
    {
        int tabs = Math.Max(1, AutoSynthPlugin.MaxStashTabs) + 1;
        return tabs * (2f * ActionDelay + 3f) + 30f;
    }

    internal void BeginPhase()
    {
        ClearState();
        _phaseEnteredAt = Time.unscaledTime;
    }

    internal void ResetSession()
    {
        ClearState();
        LastStashed = 0;
    }

    private void ClearState()
    {
        _step = Step.Open;
        _tabIndex = 0;
        _openClicks = 0;
        _closeAttempts = 0;
        _nextOpenAt = 0f;
        _slotsBefore = -1;
        _stashedThisCycle = 0;
        _tabs.Clear();
        _tabLabels.Clear();
        _stash = null;
    }

    internal TickResult Tick(bool loud, out float nextDelay)
    {
        nextDelay = ActionDelay;

        if (Time.unscaledTime - _phaseEnteredAt >= PhaseBudgetSeconds()
            && _step != Step.Close && _step != Step.WaitClose && _step != Step.Settle && _step != Step.Finished)
        {
            AutoSynthPlugin.Logger.LogWarning(
                $"stash phase: timed out (step={_step}, tab={_tabIndex}) — closing the Stash panel");
            _step = Step.Close;
        }

        try
        {
            switch (_step)
            {
                case Step.Open: return TickOpen(loud, ref nextDelay);
                case Step.BuildTabs: return TickBuildTabs(loud, ref nextDelay);
                case Step.SelectTab: return TickSelectTab(loud, ref nextDelay);
                case Step.WaitTab:
                    _slotsBefore = CountOccupiedStashSlots();
                    _step = Step.Transfer;
                    nextDelay = 0.15f;
                    return TickResult.InProgress;
                case Step.Transfer: return TickTransfer(loud, ref nextDelay);
                case Step.WaitTransfer: return TickWaitTransfer(loud, ref nextDelay);
                case Step.Close: return TickClose(loud, ref nextDelay);
                case Step.WaitClose: return TickWaitClose(loud, ref nextDelay);
                case Step.Settle: return Finish(loud);
                default: return TickResult.Done;
            }
        }
        catch (Exception e)
        {
            AutoSynthPlugin.Logger.LogError($"stash tick failed: {e}");
            return Finish(loud);
        }
    }

    private TickResult TickOpen(bool loud, ref float nextDelay)
    {
        if (_stash == null) _stash = FindStash();
        if (StashOpen(_stash))
        {
            _step = Step.BuildTabs;
            nextDelay = 0.2f;
            return TickResult.InProgress;
        }
        if (Time.unscaledTime < _nextOpenAt)
        {
            nextDelay = Math.Min(0.5f, Math.Max(0.05f, _nextOpenAt - Time.unscaledTime));
            return TickResult.InProgress;
        }
        if (_openClicks >= MaxOpenClicks)
        {
            AutoSynthPlugin.Logger.LogWarning(
                "stash phase: Stash panel did not open after menu clicks — skipping this cycle");
            return Finish(loud);
        }

        var result = MainMenuAccess.TryOpenContentPanel(
            "Stash", "Stash menu button (auto-open)", loud, out float delay, out bool spent);
        if (result == MainMenuAccess.PanelResult.Failed)
        {
            AutoSynthPlugin.Logger.LogWarning(
                "stash phase: could not open the main menu for Stash — open the Stash panel yourself");
            return Finish(loud);
        }
        if (result == MainMenuAccess.PanelResult.Clicked || spent)
        {
            _openClicks++;
            _nextOpenAt = Time.unscaledTime + OpenPollSeconds;
            nextDelay = OpenPollSeconds;
        }
        else
        {
            float wait = Math.Max(0.25f, delay);
            _nextOpenAt = Time.unscaledTime + wait;
            nextDelay = wait;
        }
        return TickResult.InProgress;
    }

    private TickResult TickBuildTabs(bool loud, ref float nextDelay)
    {
        _stash = FindStash();
        if (_stash == null)
        {
            AutoSynthPlugin.Logger.LogWarning("stash phase: UI_RemakeStash not found — skipping");
            return Finish(loud);
        }
        BuildTabList(_stash);
        if (_tabs.Count == 0)
        {
            AutoSynthPlugin.Logger.LogWarning(
                "stash phase: no usable stash tabs (none unlocked) — skipping");
            _step = Step.Close;
            nextDelay = 0.2f;
            return TickResult.InProgress;
        }
        AutoSynthPlugin.Logger.LogInfo(
            $"stash phase: moving inventory into {_tabs.Count} tab(s): " +
            string.Join(", ", _tabLabels.ToArray()));
        _tabIndex = 0;
        _step = Step.SelectTab;
        nextDelay = 0.2f;
        return TickResult.InProgress;
    }

    private void BuildTabList(UI_RemakeStash stash)
    {
        _tabs.Clear();
        _tabLabels.Clear();
        if (stash == null) return;

        var all = stash.m_stashTabButtonList;
        StashTabButton material = stash._materialStashTabButton;
        if (material == null && all != null)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var tab = all[i];
                if (tab != null && tab._isMaterialStashTab) { material = tab; break; }
            }
        }
        if (material != null && IsTabUsable(material))
        {
            _tabs.Add(material);
            _tabLabels.Add("Material");
        }

        int numbered = 0;
        int limit = AutoSynthPlugin.MaxStashTabs;
        if (all != null)
        {
            for (int i = 0; i < all.Count && numbered < limit; i++)
            {
                var tab = all[i];
                if (tab == null || tab == material || tab._isMaterialStashTab) continue;
                if (!IsTabUsable(tab)) continue;
                numbered++;
                _tabs.Add(tab);
                _tabLabels.Add("#" + numbered);
            }
        }
    }

    private static bool IsTabUsable(StashTabButton tab)
    {
        if (tab == null || !tab.gameObject.activeInHierarchy) return false;
        if (tab.m_isLockedDlcTab) return false;
        var button = tab.m_button;
        return button != null && button.interactable;
    }

    private TickResult TickSelectTab(bool loud, ref float nextDelay)
    {
        if (_tabIndex < 0 || _tabIndex >= _tabs.Count)
        {
            _step = Step.Close;
            nextDelay = 0.2f;
            return TickResult.InProgress;
        }
        var tab = _tabs[_tabIndex];
        string label = _tabLabels[_tabIndex];
        if (tab == null || !tab.gameObject.activeInHierarchy)
        {
            AutoSynthPlugin.Logger.LogWarning($"stash phase: tab {label} vanished — skipping it");
            return NextTab(loud, ref nextDelay);
        }
        GameInterop.ClickButton(tab.m_button, "stash tab " + label, loud);
        _step = Step.WaitTab;
        nextDelay = ActionDelay;
        return TickResult.InProgress;
    }

    private TickResult TickTransfer(bool loud, ref float nextDelay)
    {
        if (_stash == null) _stash = FindStash();
        var transfer = _stash != null ? _stash.toggleButton_InventoryToStash : null;
        if (transfer == null || !transfer.gameObject.activeInHierarchy)
        {
            AutoSynthPlugin.Logger.LogWarning(
                "stash phase: the Stash All button is not available — closing the Stash panel");
            _step = Step.Close;
            nextDelay = 0.2f;
            return TickResult.InProgress;
        }
        string label = _tabIndex < _tabLabels.Count ? _tabLabels[_tabIndex] : "?";
        GameInterop.Click(transfer, "stash all -> " + label, loud);
        _step = Step.WaitTransfer;
        nextDelay = ActionDelay;
        return TickResult.InProgress;
    }

    private TickResult TickWaitTransfer(bool loud, ref float nextDelay)
    {
        // The inventory UI does not refresh while the Stash panel is open, but the
        // current tab's slot list does — count how many slots filled up on this tab.
        int after = CountOccupiedStashSlots();
        int moved = _slotsBefore >= 0 && after >= 0 && after > _slotsBefore
            ? after - _slotsBefore
            : 0;
        _stashedThisCycle += moved;
        string label = _tabIndex < _tabLabels.Count ? _tabLabels[_tabIndex] : "?";
        if (loud || moved > 0)
            AutoSynthPlugin.Logger.LogInfo($"stash: tab {label} moved {moved} item(s)");
        return NextTab(loud, ref nextDelay);
    }

    private TickResult NextTab(bool loud, ref float nextDelay)
    {
        _tabIndex++;
        if (_tabIndex >= _tabs.Count)
        {
            _step = Step.Close;
            nextDelay = 0.2f;
            return TickResult.InProgress;
        }
        _step = Step.SelectTab;
        nextDelay = 0.15f;
        return TickResult.InProgress;
    }

    private TickResult TickClose(bool loud, ref float nextDelay)
    {
        if (_stash == null) _stash = FindStash();
        if (!StashOpen(_stash))
        {
            _step = Step.Settle;
            nextDelay = ActionDelay;
            return TickResult.InProgress;
        }

        _closeAttempts++;
        if (_closeAttempts == 1 && _stash.button_Close != null)
        {
            GameInterop.ClickButton(_stash.button_Close, "stash close", false);
        }
        else
        {
            var toggle = GameInterop.FindMenuToggle("Stash");
            if (toggle != null && GameInterop.IsOn(toggle))
                GameInterop.Click(toggle, "Stash menu button (close)", false);
        }
        _step = Step.WaitClose;
        nextDelay = 0.5f;
        return TickResult.InProgress;
    }

    private TickResult TickWaitClose(bool loud, ref float nextDelay)
    {
        if (_stash == null || !StashOpen(_stash))
        {
            _step = Step.Settle;
            nextDelay = ActionDelay;
            return TickResult.InProgress;
        }
        if (_closeAttempts >= MaxCloseAttempts)
        {
            AutoSynthPlugin.Logger.LogWarning("stash phase: could not close the Stash panel — leaving it open");
            _step = Step.Settle;
            nextDelay = ActionDelay;
            return TickResult.InProgress;
        }
        _step = Step.Close;
        nextDelay = 0.2f;
        return TickResult.InProgress;
    }

    private TickResult Finish(bool loud)
    {
        LastStashed = _stashedThisCycle;
        _step = Step.Finished;
        if (loud || _stashedThisCycle > 0)
            AutoSynthPlugin.Logger.LogInfo(
                $"stash phase done: moved {_stashedThisCycle} item(s) from inventory to stash");
        return TickResult.Done;
    }

    private static UI_RemakeStash FindStash()
    {
        try
        {
            var um = UnityEngine.Object.FindObjectOfType<UIManager>(true);
            if (um != null && um.Ui_NewStash != null) return um.Ui_NewStash;
        }
        catch { }
        try { return UnityEngine.Object.FindObjectOfType<UI_RemakeStash>(true); }
        catch { return null; }
    }

    private static bool StashOpen(UI_RemakeStash stash)
        => stash != null && stash.gameObject.activeInHierarchy;

    // Occupied slots on the currently displayed stash tab, or -1 when unreadable.
    private int CountOccupiedStashSlots()
    {
        try
        {
            var slots = _stash != null ? _stash.m_stashSlotList : null;
            if (slots == null) return -1;
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.cdhi != null) count++;
            }
            return count;
        }
        catch { return -1; }
    }

    internal void Dump()
    {
        try
        {
            var stash = FindStash();
            var all = stash != null ? stash.m_stashTabButtonList : null;
            AutoSynthPlugin.Logger.LogInfo(
                $"dump: autoStash={AutoSynthPlugin.AutoStash} " +
                $"maxStashTabs={AutoSynthPlugin.MaxStashTabs} " +
                $"afterStashActionSeconds={AutoSynthPlugin.AfterStashActionDelay} " +
                $"stashPanel={(stash != null ? stash.gameObject.activeInHierarchy.ToString() : "null")} " +
                $"tabList={(all != null ? all.Count.ToString() : "null")} " +
                $"materialTab={(stash != null && stash._materialStashTabButton != null ? (stash._materialStashTabButton.m_isLockedDlcTab ? "locked" : "ok") : "null")} " +
                $"stashAllBtn={(stash != null && stash.toggleButton_InventoryToStash != null)} " +
                $"closeBtn={(stash != null && stash.button_Close != null)}");
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var tab = all[i];
                    if (tab == null) continue;
                    string text = tab.m_stashTabText != null ? tab.m_stashTabText.text : "";
                    AutoSynthPlugin.Logger.LogInfo(
                        $"dump: stash tab {i} material={tab._isMaterialStashTab} " +
                        $"locked={tab.m_isLockedDlcTab} active={tab.gameObject.activeInHierarchy} " +
                        $"button={(tab.m_button != null)} text='{text}'");
                }
            }
        }
        catch (Exception e)
        {
            AutoSynthPlugin.Logger.LogError($"dump stash failed: {e}");
        }
    }
}
