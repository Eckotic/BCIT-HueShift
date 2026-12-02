using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class CardRewardUI
{
    private static readonly Color GoldAccent = new Color(1f, 0.85f, 0.2f);

    public static void Show(List<GameObject> cardOffers, BattleEntity playerOwner, Action onComplete)
    {
        if (cardOffers == null || cardOffers.Count == 0)
        {
            Debug.LogWarning("CardRewardUI: No card offers available");
            onComplete?.Invoke();
            return;
        }

        Canvas canvas = BattleUI.FindCanvas();
        if (!canvas)
        {
            Debug.LogWarning("CardRewardUI: No Canvas found");
            onComplete?.Invoke();
            return;
        }

        Image dim = BattleUI.Box(canvas.transform, "CardRewardScreen", 
            null, new Color(0.03f, 0.04f, 0.07f, 0.86f), false);
        dim.raycastTarget = true;
        BattleUI.Stretch(dim.rectTransform);
        dim.transform.SetAsLastSibling();

        CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
        UITween.FadeIn(group, 0.3f);

        // Main container panel.
        Image border = BattleUI.Box(dim.transform, "RewardCard", 
            UIShapes.RoundedRect(32), GoldAccent);
        border.rectTransform.sizeDelta = new Vector2(1280f, 760f);
        BattleUI.Shadow(border, 14f, 0.6f);

        Image panel = BattleUI.Box(border.transform, "Panel", 
            UIShapes.RoundedRect(28), UIShapes.Hex("1C1F2B"));
        BattleUI.Stretch(panel.rectTransform, 6f);

        // Header text.
        TextMeshProUGUI titleText = BattleUI.Text(panel.transform, "Title", 
            "CHOOSE A CARD", 72f, Color.white, FontStyles.Bold);
        titleText.characterSpacing = 5f;
        titleText.rectTransform.sizeDelta = new Vector2(900f, 90f);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, 290f);
        BattleUI.TextShadow(titleText);

        TextMeshProUGUI subtitleText = BattleUI.Text(panel.transform, "Subtitle", 
            "Add a card to your run deck", 32f, UIShapes.TextMuted, FontStyles.Normal);
        subtitleText.rectTransform.sizeDelta = new Vector2(900f, 50f);
        subtitleText.rectTransform.anchoredPosition = new Vector2(0f, 225f);

        // Horizontal row holding the cards.
        RectTransform cardsRow = BattleUI.Rect(panel.transform, "CardsRow");
        cardsRow.sizeDelta = new Vector2(1140f, 400f);
        cardsRow.anchoredPosition = new Vector2(0f, 10f);

        HorizontalLayoutGroup layout = cardsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 70f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        bool resolved = false;
        void CloseAndContinue()
        {
            if (resolved)
            {
                return;
            }
            resolved = true;
            UnityEngine.Object.Destroy(dim.gameObject);
            onComplete?.Invoke();
        }

        // Instantiate each card so its CardView displays real art, cost, and text.
        foreach (GameObject prefab in cardOffers)
        {
            if (prefab == null)
            {
                continue;
            }

            GameObject cardInstance = UnityEngine.Object.Instantiate(prefab, cardsRow);
            cardInstance.transform.localScale = Vector3.one * 1.15f;

            Card card = cardInstance.GetComponent<Card>();
            if (card != null)
            {
                card.owner = playerOwner;
            }

            CardView view = cardInstance.GetComponent<CardView>();
            if (view != null)
            {
                view.Refresh();
            }

            if (cardInstance.GetComponent<UIHover>() == null)
            {
                cardInstance.AddComponent<UIHover>();
            }

            Button button = cardInstance.GetComponent<Button>();
            if (button == null)
            {
                button = cardInstance.AddComponent<Button>();
            }
            button.interactable = true;
            button.onClick.RemoveAllListeners();

            GameObject chosenPrefab = prefab;
            button.onClick.AddListener(() =>
            {
                RunManager.Instance.AddCardToDeck(chosenPrefab);
                CloseAndContinue();
            });
        }

        Button skipButton = BattleUI.StyledButton(
            panel.transform,
            "SkipButton",
            "SKIP",
            UIShapes.Hex("2E3346"),
            UIShapes.TextLight,
            new Vector2(280f, 80f),
            32f
        );
        ((RectTransform)skipButton.transform).anchoredPosition = new Vector2(0f, -285f);
        skipButton.onClick.AddListener(CloseAndContinue);

        UITween.PopIn(border.transform, 0.4f, 0.6f, 0.1f);
    }
}