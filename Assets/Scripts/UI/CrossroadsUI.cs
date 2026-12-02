using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class CrossroadsUI
{
    public static void Show(BattleEntity playerOwner, Action<EncounterSetup> onEncounterSelected)
    {
        Canvas canvas = BattleUI.FindCanvas();
        if (!canvas)
        {
            Debug.LogWarning("CrossroadsUI: No Canvas found.");
            onEncounterSelected?.Invoke(RunManager.Instance.BuildEncounterForFloor(RunManager.Instance.CurrentFloor, false, false));
            return;
        }

        RunManager run = RunManager.Instance;
        List<CrossroadsChoice> choices = run.RollCrossroadsChoices();

        // Dim backdrop.
        Image dim = BattleUI.Box(canvas.transform, "CrossroadsScreen", null, new Color(0.04f, 0.05f, 0.09f, 0.92f), false);
        dim.raycastTarget = true;
        BattleUI.Stretch(dim.rectTransform);
        dim.transform.SetAsLastSibling();

        CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
        UITween.FadeIn(group, 0.25f);

        // Main panel.
        Image border = BattleUI.Box(dim.transform, "CrossroadsBorder", UIShapes.RoundedRect(32), UIShapes.Hex("3B425C"));
        border.rectTransform.sizeDelta = new Vector2(1460f, 820f);
        BattleUI.Shadow(border, 14f, 0.6f);

        Image panel = BattleUI.Box(border.transform, "Panel", UIShapes.RoundedRect(28), UIShapes.Hex("1C1F2B"));
        BattleUI.Stretch(panel.rectTransform, 6f);

        // Header
        TextMeshProUGUI titleText = BattleUI.Text(
            panel.transform,
            "Title",
            $"CROSSROADS  —  STEP {run.CurrentFloor} / {run.TotalFloors}",
            62f,
            Color.white,
            FontStyles.Bold
        );
        titleText.characterSpacing = 4f;
        titleText.rectTransform.sizeDelta = new Vector2(1200f, 80f);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, 320f);
        BattleUI.TextShadow(titleText);

        TextMeshProUGUI statusText = BattleUI.Text(
            panel.transform,
            "Status",
            $"HP: {run.PlayerCurrentHP} / {run.PlayerMaxHP}    |    DECK: {run.MasterDeck.Count} CARDS",
            30f,
            UIShapes.TextMuted,
            FontStyles.Bold
        );
        statusText.rectTransform.sizeDelta = new Vector2(1100f, 45f);
        statusText.rectTransform.anchoredPosition = new Vector2(0f, 250f);

        // Horizontal row of path cards.
        RectTransform row = BattleUI.Rect(panel.transform, "ChoicesRow");
        row.sizeDelta = new Vector2(1340f, 430f);
        row.anchoredPosition = new Vector2(0f, 5f);

        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 45f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        foreach (CrossroadsChoice choice in choices)
        {
            CrossroadsChoice currentChoice = choice;
            BuildPathCard(row, currentChoice, () =>
            {
                if (currentChoice.nodeType == CrossroadsNodeType.PrismShrine)
                {
                    UnityEngine.Object.Destroy(dim.gameObject);
                    ShowShrineOptions(playerOwner, onEncounterSelected);
                }
                else
                {
                    UnityEngine.Object.Destroy(dim.gameObject);
                    onEncounterSelected?.Invoke(currentChoice.encounter);
                }
            });
        }

        // inspect current run deck.
        Button deckButton = BattleUI.StyledButton(
            panel.transform,
            "ViewDeckButton",
            $"VIEW DECK ({run.MasterDeck.Count})",
            UIShapes.Hex("2E3346"),
            UIShapes.TextLight,
            new Vector2(340f, 75f),
            28f
        );
        ((RectTransform)deckButton.transform).anchoredPosition = new Vector2(0f, -315f);
        deckButton.onClick.AddListener(() => ShowDeckOverlay(canvas.transform, playerOwner, false, null));

        UITween.PopIn(border.transform, 0.35f, 0.85f, 0.05f);
    }

    private static void BuildPathCard(Transform parent, CrossroadsChoice choice, Action onSelect)
    {
        Image cardBorder = BattleUI.Box(parent, $"Path_{choice.title}", UIShapes.RoundedRect(26), choice.accentColor);
        cardBorder.raycastTarget = true;
        cardBorder.rectTransform.sizeDelta = new Vector2(400f, 410f);
        BattleUI.Shadow(cardBorder, 10f, 0.5f);

        Image cardBg = BattleUI.Box(cardBorder.transform, "Bg", UIShapes.RoundedRect(22), UIShapes.Hex("242838"));
        BattleUI.Stretch(cardBg.rectTransform, 5f);

        TextMeshProUGUI header = BattleUI.Text(cardBg.transform, "Header", choice.title, 38f, choice.accentColor, FontStyles.Bold);
        header.characterSpacing = 3f;
        header.rectTransform.sizeDelta = new Vector2(360f, 60f);
        header.rectTransform.anchoredPosition = new Vector2(0f, 130f);

        Image divider = BattleUI.Box(cardBg.transform, "Divider", UIShapes.RoundedRect(3), choice.accentColor);
        divider.rectTransform.sizeDelta = new Vector2(140f, 5f);
        divider.rectTransform.anchoredPosition = new Vector2(0f, 85f);

        TextMeshProUGUI body = BattleUI.Text(cardBg.transform, "Body", choice.subtitle, 28f, UIShapes.TextLight, FontStyles.Normal);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.rectTransform.sizeDelta = new Vector2(350f, 140f);
        body.rectTransform.anchoredPosition = new Vector2(0f, -5f);

        TextMeshProUGUI reward = BattleUI.Text(cardBg.transform, "Reward", choice.rewardHint, 24f, UIShapes.TextMuted, FontStyles.Bold);
        reward.textWrappingMode = TextWrappingModes.Normal;
        reward.rectTransform.sizeDelta = new Vector2(350f, 70f);
        reward.rectTransform.anchoredPosition = new Vector2(0f, -135f);

        Button btn = cardBorder.gameObject.AddComponent<Button>();
        btn.targetGraphic = cardBorder;
        cardBorder.gameObject.AddComponent<UIHover>();
        btn.onClick.AddListener(() => onSelect?.Invoke());
    }

    private static void ShowShrineOptions(BattleEntity playerOwner, Action<EncounterSetup> onEncounterSelected)
    {
        Canvas canvas = BattleUI.FindCanvas();
        if (!canvas) return;

        RunManager run = RunManager.Instance;
        int healAmount = Mathf.Max(10, Mathf.RoundToInt(run.PlayerMaxHP * 0.3f));

        Image dim = BattleUI.Box(canvas.transform, "ShrineScreen", null, new Color(0.04f, 0.05f, 0.09f, 0.92f), false);
        dim.raycastTarget = true;
        BattleUI.Stretch(dim.rectTransform);
        dim.transform.SetAsLastSibling();

        Image border = BattleUI.Box(dim.transform, "ShrineBorder", UIShapes.RoundedRect(32), new Color(0.35f, 0.88f, 0.65f));
        border.rectTransform.sizeDelta = new Vector2(960f, 540f);
        BattleUI.Shadow(border, 14f, 0.6f);

        Image panel = BattleUI.Box(border.transform, "Panel", UIShapes.RoundedRect(28), UIShapes.Hex("1C1F2B"));
        BattleUI.Stretch(panel.rectTransform, 6f);

        TextMeshProUGUI title = BattleUI.Text(panel.transform, "Title", "PRISM SHRINE", 64f, Color.white, FontStyles.Bold);
        title.rectTransform.sizeDelta = new Vector2(880f, 80f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 175f);

        TextMeshProUGUI desc = BattleUI.Text(
            panel.transform,
            "Desc",
            $"Current HP: {run.PlayerCurrentHP} / {run.PlayerMaxHP}   |   Deck Size: {run.MasterDeck.Count}",
            30f,
            UIShapes.TextMuted,
            FontStyles.Normal
        );
        desc.rectTransform.sizeDelta = new Vector2(860f, 50f);
        desc.rectTransform.anchoredPosition = new Vector2(0f, 100f);

        // Option 1: Heal.
        Button healBtn = BattleUI.StyledButton(
            panel.transform,
            "MendButton",
            $"MEND (+{healAmount} HP)",
            new Color(0.35f, 0.88f, 0.65f),
            UIShapes.Hex("12161F"),
            new Vector2(390f, 100f),
            30f
        );
        ((RectTransform)healBtn.transform).anchoredPosition = new Vector2(-215f, -25f);
        healBtn.onClick.AddListener(() =>
        {
            run.HealPlayer(healAmount);
            run.AdvanceFloor();
            UnityEngine.Object.Destroy(dim.gameObject);
            Show(playerOwner, onEncounterSelected);
        });

        // Option 2: Remove 1 Card.
        Button purgeBtn = BattleUI.StyledButton(
            panel.transform,
            "PurgeButton",
            "PURGE 1 CARD",
            new Color(0.95f, 0.45f, 0.45f),
            UIShapes.Hex("12161F"),
            new Vector2(390f, 100f),
            30f
        );
        ((RectTransform)purgeBtn.transform).anchoredPosition = new Vector2(215f, -25f);
        purgeBtn.interactable = run.MasterDeck.Count > 1;
        purgeBtn.onClick.AddListener(() =>
        {
            ShowDeckOverlay(canvas.transform, playerOwner, true, () =>
            {
                run.AdvanceFloor();
                UnityEngine.Object.Destroy(dim.gameObject);
                Show(playerOwner, onEncounterSelected);
            });
        });

        // Back button.
        Button backBtn = BattleUI.StyledButton(
            panel.transform,
            "BackButton",
            "BACK",
            UIShapes.Hex("2E3346"),
            UIShapes.TextLight,
            new Vector2(240f, 70f),
            28f
        );
        ((RectTransform)backBtn.transform).anchoredPosition = new Vector2(0f, -175f);
        backBtn.onClick.AddListener(() =>
        {
            UnityEngine.Object.Destroy(dim.gameObject);
            Show(playerOwner, onEncounterSelected);
        });
    }

    private static void ShowDeckOverlay(Transform canvasTransform, BattleEntity playerOwner, bool purgeMode, Action onPurged)
    {
        RunManager run = RunManager.Instance;

        Image dim = BattleUI.Box(canvasTransform, "DeckViewerOverlay", null, new Color(0.02f, 0.03f, 0.06f, 0.95f), false);
        dim.raycastTarget = true;
        BattleUI.Stretch(dim.rectTransform);
        dim.transform.SetAsLastSibling();

        TextMeshProUGUI header = BattleUI.Text(
            dim.transform,
            "Header",
            purgeMode ? "SELECT A CARD TO REMOVE" : $"RUN DECK ({run.MasterDeck.Count} CARDS)",
            54f,
            Color.white,
            FontStyles.Bold
        );
        header.rectTransform.sizeDelta = new Vector2(1200f, 70f);
        header.rectTransform.anchoredPosition = new Vector2(0f, 440f);

        RectTransform gridRect = BattleUI.Rect(dim.transform, "CardGrid");
        gridRect.sizeDelta = new Vector2(1600f, 720f);
        gridRect.anchoredPosition = new Vector2(0f, 10f);

        GridLayoutGroup grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(200f, 270f);
        grid.spacing = new Vector2(25f, 25f);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 7;

        foreach (GameObject prefab in run.MasterDeck)
        {
            if (!prefab) continue;

            GameObject cardObj = UnityEngine.Object.Instantiate(prefab, gridRect);
            cardObj.transform.localScale = Vector3.one * 0.8f;

            Card card = cardObj.GetComponent<Card>();
            if (card != null) card.owner = playerOwner;

            CardView view = cardObj.GetComponent<CardView>();
            if (view != null) view.Refresh();

            Button btn = cardObj.GetComponent<Button>();
            if (btn == null) btn = cardObj.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.interactable = purgeMode;

            if (purgeMode)
            {
                if (cardObj.GetComponent<UIHover>() == null) cardObj.AddComponent<UIHover>();
                GameObject targetPrefab = prefab;
                btn.onClick.AddListener(() =>
                {
                    run.RemoveCardFromDeck(targetPrefab);
                    UnityEngine.Object.Destroy(dim.gameObject);
                    onPurged?.Invoke();
                });
            }
        }

        Button closeBtn = BattleUI.StyledButton(
            dim.transform,
            "CloseButton",
            purgeMode ? "CANCEL" : "CLOSE",
            UIShapes.Hex("2E3346"),
            UIShapes.TextLight,
            new Vector2(280f, 75f),
            30f
        );
        ((RectTransform)closeBtn.transform).anchoredPosition = new Vector2(0f, -430f);
        closeBtn.onClick.AddListener(() => UnityEngine.Object.Destroy(dim.gameObject));
    }
}