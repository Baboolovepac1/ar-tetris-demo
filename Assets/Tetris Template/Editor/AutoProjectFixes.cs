using UnityEditor;
using UnityEngine;

// Applies pending scene/project fixes after scripts compile, so they don't depend on
// someone remembering to run the "AR Tetris" menu items.
[InitializeOnLoad]
public static class AutoProjectFixes
{
    static AutoProjectFixes()
    {
        if (Application.isBatchMode)
            return;

        EditorApplication.delayCall += ApplyPending;
    }

    private static void ApplyPending()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (SceneUIFixes.IsNeeded())
            SceneUIFixes.Run();

        if (UITextUpgrade.IsNeeded())
            UITextUpgrade.Run();
        else if (UIRedesign.IsNeeded())
            UIRedesign.Run(); // needs the TextMeshPro text from the step above

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && UIRedesign.IsGameplayUINeeded())
            UIRedesign.RunGameplayUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && UIRedesign.IsEffectsUINeeded())
            UIRedesign.RunEffectsUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && UIRedesign.IsModesUINeeded())
            UIRedesign.RunModesUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && !UIRedesign.IsModesUINeeded() && UIRedesign.IsIconsUINeeded())
            UIRedesign.RunIconsUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && !UIRedesign.IsModesUINeeded() && UIRedesign.IsQuitConfirmUINeeded())
            UIRedesign.RunQuitConfirmUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && !UIRedesign.IsModesUINeeded() && UIRedesign.IsPolishUINeeded())
            UIRedesign.RunPolishUI();

        if (!UITextUpgrade.IsNeeded() && !UIRedesign.IsNeeded() && !UIRedesign.IsModesUINeeded() && !UIRedesign.IsPolishUINeeded()
            && UIRedesign.IsNeonUINeeded())
            UIRedesign.RunNeonUI();

        if (!UIRedesign.IsNeonUINeeded() && UIRedesign.IsPixelFontSwapNeeded())
            UIRedesign.RunPixelFontSwap();

        if (!UIRedesign.IsNeonUINeeded() && UIRedesign.IsPuzzleModeNeeded())
            UIRedesign.RunPuzzleMode();

        // Last, because it may restart the editor.
        if (InputSystemSetup.IsNeeded())
            InputSystemSetup.Configure();
    }
}
