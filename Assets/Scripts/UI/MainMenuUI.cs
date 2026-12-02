using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class MainMenuUI
{
    private static readonly Color TitleTop = new Color(1f, 0.85f, 0.35f);
    private static readonly Color TitleBottom = new Color(0.45f, 0.75f, 1f);
    private static readonly Color StartAccent = new Color(0.35f, 0.85f, 0.55f);

    public static void Show(Action onStartRun)
    {
        Canvas canvas = BattleUI.FindCanvas();
        if (!canvas)
        {
            Debug.LogWarning("MainMenuUI: No Canvas found; starting run immediately.");
            onStartRun?.Invoke();
            return;
        }

        // Full-screen blocking interaction with the battle scene underneath.
        Image backdrop = BattleUI.Box(canvas.transform, "MainMenuScreen", null, UIShapes.Hex("10131C"), false);
        backdrop.raycastTarget = true;
        BattleUI.Stretch(backdrop.rectTransform);
        backdrop.transform.SetAsLastSibling();

        CanvasGroup group = backdrop.gameObject.AddComponent<CanvasGroup>();
        UITween.FadeIn(group, 0.3f);

        // Ambient glow behind the menu card.
        Image glow = BattleUI.Box(backdrop.transform, "Glow", UIShapes.Glow(256), new Color(0.4f, 0.55f, 1f, 0.25f), false);
        glow.rectTransform.sizeDelta = new Vector2(1500f, 1000f);
        
        Image border = BattleUI.Box(backdrop.transform, "MenuBorder", UIShapes.RoundedRect(32), UIShapes.Hex("3B425C"));
        border.rectTransform.sizeDelta = new Vector2(880f, 580f);
        BattleUI.Shadow(border, 16f, 0.65f);

        Image panel = BattleUI.Box(border.transform, "MenuPanel", UIShapes.RoundedRect(28), UIShapes.Hex("1C1F2B"));
        BattleUI.Stretch(panel.rectTransform, 6f);

        // Title.
        TextMeshProUGUI titleText = BattleUI.Text(panel.transform, "Title", "HUESHIFT", 128f, Color.white, FontStyles.Bold);
        titleText.characterSpacing = 8f;
        titleText.enableVertexGradient = true;
        titleText.colorGradient = new VertexGradient(TitleTop, TitleTop, TitleBottom, TitleBottom);
        titleText.rectTransform.sizeDelta = new Vector2(820f, 160f);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, 150f);
        BattleUI.TextShadow(titleText);

        // Tagline.
        TextMeshProUGUI subtitleText = BattleUI.Text(
            panel.transform,
            "Subtitle",
            "Mix primaries. Shift your hue. Conquer the prism.",
            32f,
            UIShapes.TextMuted,
            FontStyles.Normal
        );
        subtitleText.rectTransform.sizeDelta = new Vector2(780f, 50f);
        subtitleText.rectTransform.anchoredPosition = new Vector2(0f, 50f);

        // Start Run button.
        Button startButton = BattleUI.StyledButton(
            panel.transform,
            "StartRunButton",
            "START RUN",
            StartAccent,
            UIShapes.Hex("12161F"),
            new Vector2(400f, 95f),
            38f
        );
        ((RectTransform)startButton.transform).anchoredPosition = new Vector2(0f, -65f);
        startButton.onClick.AddListener(() =>
        {
            UnityEngine.Object.Destroy(backdrop.gameObject);
            onStartRun?.Invoke();
        });

        // Quit button.
        Button quitButton = BattleUI.StyledButton(
            panel.transform,
            "QuitButton",
            "QUIT",
            UIShapes.Hex("2E3346"),
            UIShapes.TextLight,
            new Vector2(280f, 75f),
            30f
        );
        ((RectTransform)quitButton.transform).anchoredPosition = new Vector2(0f, -180f);
        quitButton.onClick.AddListener(() =>
        {
            Debug.Log("MainMenuUI: Quit clicked.");
            Application.Quit();
        });

        UITween.PopIn(border.transform, 0.4f, 0.85f, 0.05f);
    }
}