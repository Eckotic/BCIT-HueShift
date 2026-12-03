using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TurnManager : MonoBehaviour
{
    [SerializeField] private BattleEntity player;
    [SerializeField] private BattleEntity enemy;
    [Tooltip("Only used if the Encounters list is empty.")]
    [SerializeField] private int enemyAttackDamage = 5;
    [Tooltip("Found automatically in the scene if left empty.")]
    [SerializeField] private DeckManager deckManager;

    [Header("Run & Crossroads")]
    [SerializeField] private bool showMainMenuOnStart = true;
    [SerializeField] private int totalRunFloors = 5;
    [Tooltip("Standard enemy pool. Filled by HueShift > Build Enemies.")]
    [SerializeField] private List<EnemyData> encounters = new List<EnemyData>();
    [Tooltip("Optional separate Elite pool. Falls back to scaled standard enemies if empty.")]
    [SerializeField] private List<EnemyData> eliteEnemies = new List<EnemyData>();
    [Tooltip("Optional separate Boss pool. Falls back to heavily scaled standard enemies if empty.")]
    [SerializeField] private List<EnemyData> bossEnemies = new List<EnemyData>();
    [Tooltip("Cards that can appear in post-battle rewards.")]
    [SerializeField] private List<GameObject> rewardDeck = new List<GameObject>();
    [Tooltip("How many cards are offered after each fight.")]
    [SerializeField] private int rewardChoicesCount = 3;
    [Tooltip("Seconds between an enemy dying and the reward/crossroads screen appearing.")]
    [SerializeField] private float pauseBetweenFights = 1f;

    [Header("Pacing")]
    [Tooltip("Seconds between the enemy's actions. Lower = snappier enemy turns.")]
    [SerializeField] private float enemyActionGap = 0.45f;

    [Header("Intent label")]
    [Tooltip("Screen-pixel offset of the intent label from the top of the enemy sprite.")]
    [SerializeField] private Vector2 intentOffset = new Vector2(0f, 10f);

    private static readonly Color EnemyAccent = new Color(0.9f, 0.28f, 0.3f);
    private static readonly Color PlayerAccent = new Color(0.45f, 0.5f, 1f);

    private BattleHUD hud;
    private EntityVisual enemyVisual;
    private EntityVisual playerVisual;
    private TMP_Text intentText;
    private EncounterSetup activeEncounter;
    private int moveIndex;
    private bool battleOver;
    private bool switchingFight;
    private bool enemyTurnRunning;

    private EnemyData CurrentEnemy => activeEncounter != null ? activeEncounter.baseEnemy : null;

    void Awake()
    {
        if (deckManager == null)
        {
            deckManager = FindFirstObjectByType<DeckManager>();
        }
    }

    void Start()
    {
        enemyVisual = FindVisualFor(enemy);
        playerVisual = FindVisualFor(player);
        intentText = BattleUI.CreateIntentLabel();
        hud = BattleHUD.Create(player, enemy, deckManager, playerVisual, enemyVisual, EnemyTitle);

        if (enemy)
        {
            enemy.OnDied += HandleEnemyDied;
        }
        if (player)
        {
            player.OnDied += HandlePlayerDied;
        }

        RunManager run = RunManager.Instance;
        run.ConfigurePools(encounters, eliteEnemies, bossEnemies, totalRunFloors);
        if (run.RewardDeck.Count == 0 && rewardDeck.Count > 0)
        {
            run.SetRewardDeck(rewardDeck);
        }

        if (showMainMenuOnStart)
        {
            if (deckManager) deckManager.SetInputLocked(true);
            if (hud != null) hud.SetEndTurnInteractable(false);

            MainMenuUI.Show(() => BeginFreshRun());
        }
        else
        {
            BeginFreshRun();
        }
    }

    private void BeginFreshRun()
    {
        RunManager run = RunManager.Instance;
        IReadOnlyList<GameObject> starterDeck = deckManager != null ? deckManager.StarterCardPrefabs : null;
        int startingMaxHP = player != null ? player.MaxHealth : 100;

        run.StartNewRun(starterDeck, startingMaxHP, rewardDeck);

        if (player != null)
        {
            player.SetHealthValues(run.PlayerCurrentHP, run.PlayerMaxHP);
            player.ResetBlock();
            player.SetCardColor(CardColor.White);
        }

        EncounterSetup firstFight = run.BuildEncounterForFloor(1, false, false);
        if (firstFight != null)
        {
            LoadEncounter(firstFight, true);
        }

        if (deckManager != null) deckManager.SetInputLocked(false);
        if (hud != null) hud.SetEndTurnInteractable(true);

        UpdateIntent();
        StartCoroutine(OpeningBanner());
    }

    void OnDestroy()
    {
        if (enemy != null)
        {
            enemy.OnDied -= HandleEnemyDied;
        }
        if (player != null)
        {
            player.OnDied -= HandlePlayerDied;
        }
    }

    void LateUpdate()
    {
        if (!intentText || !enemyVisual || !enemyVisual.Body || !Camera.main)
        {
            return;
        }
        RectTransform label = intentText.transform.parent as RectTransform;
        if (!label || label.GetComponent<Canvas>() != null)
        {
            label = intentText.rectTransform;
        }
        float bob = Mathf.Sin(Time.time * 2.5f) * 4f;

        if (hud != null)
        {
            Vector3 anchor = hud.EnemyPanelBottomCentre();
            float scale = label.lossyScale.y;
            float height = label.rect.height * scale;
            label.position = anchor + new Vector3(intentOffset.x * scale, -14f * scale - height + intentOffset.y * scale - 10f * scale + bob * scale, 0f);
            return;
        }

        Bounds bounds = enemyVisual.VisibleBounds();
        Vector3 screen = Camera.main.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        label.position = screen + (Vector3)intentOffset + Vector3.up * bob;
    }

    private IEnumerator OpeningBanner()
    {
        yield return new WaitForSeconds(0.5f);
        if (hud && !battleOver)
        {
            hud.ShowBanner("YOUR TURN", PlayerAccent);
        }
    }

    public void EndTurn()
    {
        if (battleOver || switchingFight || enemyTurnRunning)
        {
            return;
        }
        StartCoroutine(EnemyTurn());
    }

    private IEnumerator EnemyTurn()
    {
        enemyTurnRunning = true;
        if (hud)
        {
            hud.SetEndTurnInteractable(false);
        }

        if (deckManager)
        {
            deckManager.SetInputLocked(true);
            deckManager.DiscardHand();
        }
        yield return new WaitForSeconds(0.35f);

        float bannerTime = hud ? hud.ShowBanner("ENEMY TURN", EnemyAccent) : 0f;
        yield return new WaitForSeconds(bannerTime + 0.1f);

        if (enemy && !enemy.IsDead)
        {
            enemy.ResetBlock();
            enemy.StartOwnTurn();

            EnemyMove move = CurrentMove();
            int times = enemy.CurrentColor == CardColor.Yellow ? 2 : 1;
            for (int i = 0; i < times && !battleOver; i++)
            {
                if (move.type == EnemyMoveType.Attack && enemyVisual && playerVisual)
                {
                    enemyVisual.Lunge(playerVisual.transform.position);
                    Sfx.Play(t => t.enemyAttack, 0.8f, 0.1f);
                    yield return new WaitForSeconds(0.2f);
                }
                DoMove(move);
                yield return new WaitForSeconds(enemyActionGap);
            }
            moveIndex++;
        }

        if (battleOver)
        {
            enemyTurnRunning = false;
            yield break;
        }

        if (player)
        {
            player.ResetBlock();
            player.StartOwnTurn();
        }

        if (hud )
        {
            hud.ShowBanner("YOUR TURN", PlayerAccent);
        }
        yield return new WaitForSeconds(0.3f);

        if (deckManager)
        {
            deckManager.StartPlayerTurn();
            deckManager.SetInputLocked(false);
        }
        UpdateIntent();
        enemyTurnRunning = false;
        if (hud)
        {
            hud.SetEndTurnInteractable(true);
        }
    }

    #region Enemy Action

    private int ScaledMoveAmount(EnemyMove move)
    {
        int bonus = activeEncounter != null ? activeEncounter.flatBonusPower : 0;
        return Mathf.Max(1, move.amount + bonus);
    }

    private EnemyMove CurrentMove()
    {
        EnemyData data = CurrentEnemy;
        if (!data || data.moves.Count == 0)
        {
            return new EnemyMove(EnemyMoveType.Attack, enemyAttackDamage);
        }
        return data.moves[moveIndex % data.moves.Count];
    }

    private void DoMove(EnemyMove move)
    {
        int amount = ScaledMoveAmount(move);
        switch (move.type)
        {
            case EnemyMoveType.Attack:
                if (player)
                {
                    player.TakeDamage(enemy.OutgoingDamage(amount));
                }
                break;
            case EnemyMoveType.Block:
                enemy.GainBlock(enemy.BlockGain(amount, enemy.CurrentColor));
                break;
        }
    }

    private void UpdateIntent()
    {
        if (!intentText)
        {
            return;
        }
        bool show = !(battleOver || !enemy || enemy.IsDead);
        Transform pill = intentText.transform.parent;
        if (pill && !pill.GetComponent<Canvas>())
        {
            pill.gameObject.SetActive(show);
        }
        if (!show)
        {
            intentText.text = "";
            return;
        }

        EnemyMove move = CurrentMove();
        int amount = ScaledMoveAmount(move);
        string times = enemy.CurrentColor == CardColor.Yellow ? "  x2" : "";
        if (move.type == EnemyMoveType.Attack)
        {
            intentText.text = $"<color=#FF6B6B>ATTACK {enemy.OutgoingDamage(amount)}{times}</color>";
        }
        else
        {
            intentText.text = $"<color=#6BB8FF>BLOCK {enemy.BlockGain(amount, enemy.CurrentColor)}{times}</color>";
        }
    }
    
    #endregion

    #region Encounters, Crossroads, Win & Lose 

    private void LoadEncounter(EncounterSetup setup, bool resetPlayerSide)
    {
        activeEncounter = setup;
        RunManager.Instance.SetActiveEncounter(setup);
        moveIndex = 0;

        EnemyData data = setup.baseEnemy;
        enemy.Setup(setup.scaledMaxHealth, setup.color);
        if (enemyVisual && data)
        {
            enemyVisual.SetLook(data.bodySprite, data.outlineSprite, data.tintBody);
            enemyVisual.PlayEntrance();
        }
        Sfx.Play(t => t.enemySpawn, 0.8f);

        if (resetPlayerSide)
        {
            if (player)
            {
                player.SetHealthValues(RunManager.Instance.PlayerCurrentHP, RunManager.Instance.PlayerMaxHP);
                player.ResetBlock();
                player.SetCardColor(CardColor.White);
            }
            if (deckManager)
            {
                deckManager.ResetForNewFight();
            }
        }

        Debug.Log($"Floor {RunManager.Instance.CurrentFloor}/{RunManager.Instance.TotalFloors}: {setup.titleOverride} ({setup.color}, {setup.scaledMaxHealth} HP).");
        UpdateIntent();
    }

    private void HandleEnemyDied()
    {
        if (battleOver || switchingFight)
        {
            return;
        }

        switchingFight = true;
        if (deckManager)
        {
            deckManager.SetInputLocked(true);
        }
        if (hud)
        {
            hud.SetEndTurnInteractable(false);
        }
        if (enemyVisual)
        {
            enemyVisual.PlayDeath();
        }
        Sfx.Play(t => t.enemyDeath);
        UpdateIntent();
        StartCoroutine(NextFightAfterPause());
    }

    private IEnumerator NextFightAfterPause()
    {
        yield return new WaitForSeconds(pauseBetweenFights);

        RunManager run = RunManager.Instance;
        bool wasBoss = activeEncounter != null && activeEncounter.isBoss;
        bool wasElite = activeEncounter != null && activeEncounter.isElite;

        run.EncounterCompleted();
        if (player)
        {
            run.SavePlayerHealth(player.CurrentHealth, player.MaxHealth);
        }

        if (wasElite)
        {
            run.IncreaseMaxHealth(10);
            if (player)
            {
                player.SetHealthValues(run.PlayerCurrentHP, run.PlayerMaxHP);
            }
        }

        if (wasBoss)
        {
            switchingFight = false;
            battleOver = true;
            UpdateIntent();
            Sfx.Play(t => t.victory);
            BattleUI.ShowEndScreen(
                "Victory!",
                $"You conquered the prism!",
                new Color(1f, 0.85f, 0.2f),
                "Main Menu",
                Restart
            );
            yield break;
        }

        // Standard or Elite win: Draft a card, then open the Crossroads screen.
        List<GameObject> offers = run.RollCardRewards(rewardChoicesCount);
        CardRewardUI.Show(offers, player, () =>
        {
            CrossroadsUI.Show(player, chosenEncounter =>
            {
                if (chosenEncounter != null)
                {
                    LoadEncounter(chosenEncounter, true);
                    if (hud)
                    {
                        hud.ShowBanner($"{chosenEncounter.titleOverride.ToUpperInvariant()}  (STEP {run.CurrentFloor}/{run.TotalFloors})", EnemyAccent);
                    }
                }
                switchingFight = false;
                if (deckManager)
                {
                    deckManager.SetInputLocked(false);
                }
                if (hud)
                {
                    hud.SetEndTurnInteractable(true);
                }
            });
        });
    }

    private void HandlePlayerDied()
    {
        if (battleOver)
        {
            return;
        }

        battleOver = true;
        if (deckManager)
        {
            deckManager.SetInputLocked(true);
        }
        UpdateIntent();
        if (playerVisual)
        {
            playerVisual.PlayDeath();
        }
        StartCoroutine(DefeatAfterPause());
    }

    private IEnumerator DefeatAfterPause()
    {
        yield return new WaitForSeconds(0.8f);
        Sfx.Play(t => t.defeat);
        string killer = activeEncounter != null ? activeEncounter.titleOverride : "the enemy";
        BattleUI.ShowEndScreen(
            "Defeat",
            $"You fell to {killer} on step {RunManager.Instance.CurrentFloor}.",
            new Color(1f, 0.35f, 0.35f),
            "Main Menu",
            Restart
        );
    }

    private void Restart()
    {
        RunManager.Instance.ResetRun();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private string EnemyTitle()
    {
        string title = activeEncounter != null
            ? activeEncounter.titleOverride
            : (enemy ? enemy.gameObject.name : "Enemy");
        return $"{title.ToUpperInvariant()}  {RunManager.Instance.CurrentFloor}/{RunManager.Instance.TotalFloors}";
    }

    private static EntityVisual FindVisualFor(BattleEntity entity)
    {
        if (entity == null)
        {
            return null;
        }
        foreach (EntityVisual visual in FindObjectsByType<EntityVisual>(FindObjectsSortMode.None))
        {
            if (visual.Entity == entity)
            {
                return visual;
            }
        }
        Debug.LogWarning($"TurnManager: no EntityVisual found for {entity.name}, its animations won't play.");
        return null;
    }
    #endregion
}