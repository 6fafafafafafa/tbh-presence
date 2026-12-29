using System;
using TaskbarHero;
using TaskbarHero.Data;
using TaskbarHero.UI;
using UnityEngine;

namespace TbhAutoSynth;

// Owns the Corrosion phase: select the Corrosion recipe on the Cube's main
// dropdown, click the Cube's own auto-fill button so the game's filter decides
// which items go in, then click the trigger to run the corrosion. Repeats up to
// MaxCorrosionBatchesPerCycle times (or until auto-fill places nothing), then
// hands the cube back on the Synthesis recipe so the Synthesis phase finds it the
// way it left it. No item filtering is done here — the game owns the filter.
internal sealed class CorrosionRunner
{
    internal enum TickResult { InProgress, Done }

    private enum Step { Recipe, Fill, CheckFill, Trigger, Confirm, Settle, Restore, Finished }

    private const int MaxRecipeAttempts = 8;
    private const int MaxConfirmAttempts = 4;

    private Step _step;
    private int _recipeAttempts;
    private int _restoreAttempts;
    private int _confirmAttempts;
    private int _batches;
    private int _batchItemCount;
    private int _corrodedThisCycle;
    private float _phaseEnteredAt;
    private bool _recipeSwitched;

    internal int LastCorroded { get; private set; }

    private static float PhaseBudgetSeconds()
    {
        float perBatch = 2f * AutoSynthPlugin.AfterFillDelay + AutoSynthPlugin.AfterSynthDelay + 4f;
        return AutoSynthPlugin.MaxCorrosionBatchesPerCycle * perBatch + 20f;
    }

    internal void BeginPhase()
    {
        ClearState();
        _phaseEnteredAt = Time.unscaledTime;
    }

    internal void ResetSession()
    {
        ClearState();
        LastCorroded = 0;
    }

    private void ClearState()
    {
        _step = Step.Recipe;
        _recipeAttempts = 0;
        _restoreAttempts = 0;
        _confirmAttempts = 0;
        _batches = 0;
        _batchItemCount = 0;
        _corrodedThisCycle = 0;
        _recipeSwitched = false;
    }

    internal TickResult Tick(UI_Cube cube, bool loud, out float nextDelay)
    {
        nextDelay = AutoSynthPlugin.AfterFillDelay;

        if (Time.unscaledTime - _phaseEnteredAt >= PhaseBudgetSeconds() && _step != Step.Restore)
        {
            AutoSynthPlugin.Logger.LogWarning(
                $"corrosion phase: timed out (step={_step}, batches={_batches}) — restoring the Synthesis recipe");
            _step = Step.Restore;
        }

        try
        {
            switch (_step)
            {
                case Step.Recipe: return TickRecipe(loud, ref nextDelay);
                case Step.Fill: return TickFill(cube, loud, ref nextDelay);
                case Step.CheckFill: return TickCheckFill(cube, loud, ref nextDelay);
                case Step.Trigger: return TickTrigger(cube, loud, ref nextDelay);
                case Step.Confirm: return TickConfirm(cube, loud, ref nextDelay);
                case Step.Settle: return TickSettle(cube, loud, ref nextDelay);
                default: return TickRestore(loud, ref nextDelay);
            }
        }
        catch (Exception e)
        {
            AutoSynthPlugin.Logger.LogError($"corrosion tick failed: {e}");
            _step = Step.Restore;
            return TickResult.InProgress;
        }
    }

    private TickResult TickRecipe(bool loud, ref float nextDelay)
    {
        _recipeAttempts++;
        if (_recipeAttempts == 1)
        {
            OpenRecipeDropdown();
            nextDelay = AutoSynthPlugin.AfterFillDelay;
            return TickResult.InProgress;
        }

        string detail;
        if (GameInterop.TrySelectMainRecipe(ERecipeType.CORROSION, out detail))
        {
            _recipeSwitched = true;
            AutoSynthPlugin.Logger.LogInfo("corrosion phase: " + detail);
            CloseRecipeDropdown();
            _step = Step.Fill;
            nextDelay = AutoSynthPlugin.AfterFillDelay;
            return TickResult.InProgress;
        }

        if (detail != null && detail.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            AutoSynthPlugin.Logger.LogWarning("corrosion phase: " + detail + " — skipping");
            return Finish(loud);
        }
        if (_recipeAttempts >= MaxRecipeAttempts)
        {
            AutoSynthPlugin.Logger.LogWarning($"corrosion phase: {detail} — giving up for this cycle");
            GameInterop.DumpMainRecipes();
            return Finish(loud);
        }
        AutoSynthPlugin.Logger.LogInfo($"corrosion phase: {detail}");
        OpenRecipeDropdown();
        nextDelay = AutoSynthPlugin.AfterFillDelay;
        return TickResult.InProgress;
    }

    // Click the Cube's own auto-fill button ("自动放入") and let the game's filter
    // fill the cube for the selected Corrosion recipe. Under Corrosion the game
    // shows its category auto-fill button; toggleButton_AutoFill is the fallback
    // when a build exposes only that one.
    private TickResult TickFill(UI_Cube cube, bool loud, ref float nextDelay)
    {
        var categoryFill = cube._categoryAutoFillButton;
        var autoFill = cube.toggleButton_AutoFill;
        if (categoryFill != null && categoryFill.gameObject.activeInHierarchy)
            GameInterop.Click(categoryFill, "corrosion auto-fill", loud);
        else if (autoFill != null && autoFill.gameObject.activeInHierarchy)
            GameInterop.Click(autoFill, "corrosion auto-fill", loud);
        else
            AutoSynthPlugin.Logger.LogWarning("corrosion: no active auto-fill button found");
        _step = Step.CheckFill;
        nextDelay = AutoSynthPlugin.AfterFillDelay;
        return TickResult.InProgress;
    }

    private TickResult TickCheckFill(UI_Cube cube, bool loud, ref float nextDelay)
    {
        int slotCount;
        int filled = GameInterop.CubeFilledCount(cube, out slotCount);
        if (filled <= 0)
        {
            if (_batches == 0)
                AutoSynthPlugin.Logger.LogInfo("corrosion phase: auto-fill placed no items — nothing to corrode");
            _step = Step.Restore;
            return TickResult.InProgress;
        }
        _batchItemCount = filled;
        _step = Step.Trigger;
        nextDelay = 0.15f;
        return TickResult.InProgress;
    }

    private TickResult TickTrigger(UI_Cube cube, bool loud, ref float nextDelay)
    {
        AutoSynthPlugin.Logger.LogInfo($"corrosion: running batch {_batches + 1} with {_batchItemCount} item(s)");
        GameInterop.Click(cube.toggleButton_Trigger, "corrosion trigger", loud);
        _confirmAttempts = 0;
        _step = Step.Confirm;
        nextDelay = AutoSynthPlugin.AfterSynthDelay;
        return TickResult.InProgress;
    }

    // The Cube's shared warning panel covers alchemy and offering; if corrosion
    // ever raises it, confirm it the same way and leave the player's ask-again
    // toggle alone.
    private TickResult TickConfirm(UI_Cube cube, bool loud, ref float nextDelay)
    {
        var panel = cube.m_alchemyWarningPanel;
        bool open = panel != null && panel.activeInHierarchy;
        if (!open)
        {
            _corrodedThisCycle += _batchItemCount;
            _batches++;
            _step = Step.Settle;
            nextDelay = AutoSynthPlugin.AfterSynthDelay;
            return TickResult.InProgress;
        }
        if (_confirmAttempts >= MaxConfirmAttempts)
        {
            AutoSynthPlugin.Logger.LogWarning(
                "corrosion: the confirmation panel stayed open — restoring the Synthesis recipe");
            _step = Step.Restore;
            return TickResult.InProgress;
        }
        _confirmAttempts++;
        var confirm = cube.m_button_confirmAlchemy;
        if (confirm != null && confirm.onClick != null)
        {
            confirm.onClick.Invoke();
            AutoSynthPlugin.Logger.LogInfo("corrosion: confirmed the warning panel");
        }
        else
        {
            AutoSynthPlugin.Logger.LogWarning("corrosion: confirmation panel has no confirm button");
            _step = Step.Restore;
        }
        nextDelay = AutoSynthPlugin.AfterSynthDelay;
        return TickResult.InProgress;
    }

    private TickResult TickSettle(UI_Cube cube, bool loud, ref float nextDelay)
    {
        int slotCount;
        int filled = GameInterop.CubeFilledCount(cube, out slotCount);
        if (filled > 0)
        {
            AutoSynthPlugin.Logger.LogWarning(
                $"corrosion: {filled} item(s) are still in the cube after the batch — " +
                "leaving them alone and ending the phase");
            _step = Step.Restore;
            return TickResult.InProgress;
        }
        if (_batches >= AutoSynthPlugin.MaxCorrosionBatchesPerCycle)
        {
            AutoSynthPlugin.Logger.LogInfo(
                $"corrosion: reached MaxCorrosionBatchesPerCycle ({AutoSynthPlugin.MaxCorrosionBatchesPerCycle})");
            _step = Step.Restore;
            return TickResult.InProgress;
        }
        _step = Step.Fill;
        nextDelay = AutoSynthPlugin.AfterFillDelay;
        return TickResult.InProgress;
    }

    private TickResult TickRestore(bool loud, ref float nextDelay)
    {
        if (!_recipeSwitched) return Finish(loud);

        _restoreAttempts++;
        if (_restoreAttempts == 1)
        {
            OpenRecipeDropdown();
            nextDelay = AutoSynthPlugin.AfterFillDelay;
            return TickResult.InProgress;
        }

        string detail;
        if (GameInterop.TrySelectMainRecipe(ERecipeType.SYNTHESIS, out detail))
        {
            if (loud) AutoSynthPlugin.Logger.LogInfo("corrosion: cube returned to the Synthesis recipe");
        }
        else if (_restoreAttempts < MaxRecipeAttempts)
        {
            OpenRecipeDropdown();
            nextDelay = AutoSynthPlugin.AfterFillDelay;
            return TickResult.InProgress;
        }
        else
            AutoSynthPlugin.Logger.LogWarning(
                "corrosion: could not switch the cube back to Synthesis (" + detail + ")");

        CloseRecipeDropdown();
        _recipeSwitched = false;
        return Finish(loud);
    }

    private static ComboBoxButton MainRecipeCombo()
    {
        var cube = UnityEngine.Object.FindObjectOfType<UI_Cube>(true);
        return cube != null ? cube.m_mainRecipeToggleBtn : null;
    }

    private static void CloseRecipeDropdown()
    {
        GameInterop.CloseComboBox(MainRecipeCombo(), "main recipe dropdown (close)");
    }

    private static void OpenRecipeDropdown()
    {
        GameInterop.OpenComboBox(MainRecipeCombo(), "main recipe dropdown (open)");
    }

    private TickResult Finish(bool loud)
    {
        LastCorroded = _corrodedThisCycle;
        _step = Step.Finished;
        if (loud || _corrodedThisCycle > 0)
            AutoSynthPlugin.Logger.LogInfo(
                $"corrosion phase done: corroded {_corrodedThisCycle} item(s) in {_batches} batch(es)");
        return TickResult.Done;
    }

    internal void Dump()
    {
        try
        {
            AutoSynthPlugin.Logger.LogInfo(
                $"dump: autoCorrosion={AutoSynthPlugin.AutoCorrosion} " +
                $"maxBatches={AutoSynthPlugin.MaxCorrosionBatchesPerCycle}");
            GameInterop.DumpMainRecipes();
        }
        catch (Exception e)
        {
            AutoSynthPlugin.Logger.LogError($"dump corrosion failed: {e}");
        }
    }
}
