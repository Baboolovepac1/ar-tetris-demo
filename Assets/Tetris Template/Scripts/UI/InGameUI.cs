using UnityEngine;
using TMPro;

public class InGameUI : MonoBehaviour
{
    private const float HiddenOffsetY = 450f; // HUD slides up off screen while in the menu

    public TMP_Text score;
    public TMP_Text highScore;
    public TMP_Text scoreLabel;
    public TMP_Text highScoreLabel;
    public TMP_Text nextLabel;

    [Tooltip("Top bar holding the score cards; the board is framed below it.")]
    public RectTransform hud;
    [Tooltip("Frame the next-shape preview is centred in.")]
    public RectTransform nextFrame;
    [Tooltip("Frame the held shape is centred in.")]
    public RectTransform holdFrame;

    public GameObject gameOverPopUp;

    private const float CountSharpness = 12f;  // higher = the score catches up faster
    private const float BumpSeconds = 0.22f;

    private static readonly Vector3[] Corners = new Vector3[4];
    private GameMode? shownMode;
    private int shownScore;
    private int targetScore;
    private float bumpTime = -1f;
    private TMP_Text boardRisk;
    private BoardRiskModel riskModel;

    // How far the HUD is currently slid away from its resting place.
    public float HudOffsetY => hud != null ? hud.anchoredPosition.y : 0f;

    // The logical grid is shared with AR, regardless of the XR origin's pose or scale.
    public void UpdateBoardRisk()
    {
        if (GameModes.Current != GameMode.Classic ||
            GameManager.difficulty == Difficulty.Hard || hud == null)
            return;
        riskModel ??= BoardRiskModel.Load();
        if (riskModel == null)
            return;
        if (boardRisk == null)
        {
            var display = new GameObject("AI board risk", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)display.transform;
            rect.SetParent(hud, false);
            rect.anchorMin = new Vector2(.18f, 0f);
            rect.anchorMax = new Vector2(.82f, 0f);
            rect.anchoredPosition = new Vector2(0f, -25f);
            rect.sizeDelta = new Vector2(0f, 62f);
            boardRisk = display.GetComponent<TMP_Text>();
            boardRisk.font = score.font;
            boardRisk.fontSize = 37f;
            boardRisk.alignment = TextAlignmentOptions.Center;
            boardRisk.raycastTarget = false;
            boardRisk.outlineWidth = .24f;
            boardRisk.outlineColor = Color.black;
        }
        float risk = riskModel.Predict(Managers.Grid.gameGridcol);
        boardRisk.text = string.Format(Localization.Get("hud.risk"), Mathf.RoundToInt(risk * 100f));
        boardRisk.color = risk >= .5f ? new Color32(255, 175, 88, 255) : new Color32(160, 247, 255, 255);
    }

    public void UpdateScoreUI()
    {
        if (GameModes.Current == GameMode.Sprint)
            return; // Update shows lines and time instead

        // Gains count up (see Update); a lower score (new game) shows at once.
        targetScore = Managers.Score.currentScore;
        if (targetScore < shownScore || !isActiveAndEnabled)
            SetShownScore(targetScore);
        else if (targetScore > shownScore)
            bumpTime = 0f;
        highScore.text = (ShownMode == GameMode.Puzzle
            ? Mathf.Max(GameModes.PuzzleBest, Managers.Score.currentScore)
            : Managers.Score.highScore).ToString();
    }

    // Sprint shows lines left and the running time in the two score cards.
    // The block puzzle stays on screen behind its game over card, after the mode was reset.
    private static GameMode ShownMode =>
        BlockPuzzle.Current != null && BlockPuzzle.Current.InUse ? GameMode.Puzzle : GameModes.Current;

    void Update()
    {
        GameMode mode = ShownMode;
        if (boardRisk != null)
            boardRisk.enabled = Managers.Game.isGameActive && mode == GameMode.Classic &&
                                GameManager.difficulty != Difficulty.Hard;
        if (shownMode != mode)
        {
            shownMode = mode;
            bool sprint = mode == GameMode.Sprint;
            SetLabel(scoreLabel, sprint ? "hud.lines" : "hud.score");
            SetLabel(highScoreLabel, sprint ? "hud.time" : "hud.best");
            ShowCard(holdFrame, mode != GameMode.Puzzle); // the puzzle has no hold or next shape
            ShowCard(nextFrame, mode != GameMode.Puzzle);
            if (!sprint && Managers.Score != null)
            {
                SetShownScore(Managers.Score.currentScore); // replace the sprint text at once
                UpdateScoreUI();
            }
        }

        if (mode == GameMode.Sprint)
        {
            score.text = Mathf.Min(Managers.Game.linesCleared, GameModes.SprintLines) + "/" + GameModes.SprintLines;
            highScore.text = GameModes.FormatTime(Managers.Game.runTime);
        }
        else
        {
            CountUp();
        }
        Bump();
    }

    private void CountUp()
    {
        if (shownScore >= targetScore)
            return;
        float k = 1f - Mathf.Exp(-CountSharpness * Time.unscaledDeltaTime);
        SetShownScore(Mathf.Min(targetScore, shownScore + Mathf.Max(1, Mathf.CeilToInt((targetScore - shownScore) * k))));
    }

    private void SetShownScore(int value)
    {
        shownScore = value;
        score.text = value.ToString();
    }

    // The score value pops a little when points come in.
    private void Bump()
    {
        if (bumpTime < 0f)
            return;
        bumpTime += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(bumpTime / BumpSeconds);
        score.rectTransform.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(k * Mathf.PI));
        if (k >= 1f)
            bumpTime = -1f;
    }

    // The HUD card holding the given frame.
    private void ShowCard(RectTransform frame, bool visible)
    {
        Transform card = frame;
        while (card != null && card.parent != null && card.parent != hud)
            card = card.parent;
        if (card != null && card.parent == hud)
            card.gameObject.SetActive(visible);
    }

    private static void SetLabel(TMP_Text label, string key)
    {
        if (label != null && label.TryGetComponent(out LocalizedText localized))
            localized.SetKey(key);
    }

    public void InGameUIStartAnimation()
    {
        MoveHud(0f, 0.6f);
    }

    public void InGameUIEndAnimation()
    {
        MoveHud(HiddenOffsetY, 0.3f);
    }

    private void MoveHud(float offsetY, float duration)
    {
        if (hud != null)
            SimpleTween.AnchorPosY(hud, offsetY, duration, true);
    }

    // Viewport rect (0..1) of a preview frame at the HUD's resting place.
    public Rect? FrameViewportRect(RectTransform frame)
    {
        if (frame == null)
            return null;
        // A hidden card (e.g. in AR) means the preview floats in the world instead.
        for (Transform t = frame; t != null && t != hud; t = t.parent)
            if (!t.gameObject.activeSelf)
                return null;

        Canvas canvas = frame.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return null;

        var canvasRect = (RectTransform)canvas.rootCanvas.transform;
        Rect area = canvasRect.rect;
        frame.GetWorldCorners(Corners);
        Vector3 min = canvasRect.InverseTransformPoint(Corners[0]);
        Vector3 max = canvasRect.InverseTransformPoint(Corners[2]);

        return Rect.MinMaxRect(
            (min.x - area.xMin) / area.width, (min.y - HudOffsetY - area.yMin) / area.height,
            (max.x - area.xMin) / area.width, (max.y - HudOffsetY - area.yMin) / area.height);
    }
}
