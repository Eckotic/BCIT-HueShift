using System.Collections.Generic;
using UnityEngine;

public enum CrossroadsNodeType
{
    StandardBattle,
    EliteBattle,
    PrismShrine,
    Boss
}

public class EncounterSetup
{
    public EnemyData baseEnemy;
    public string titleOverride;
    public int scaledMaxHealth;
    public int flatBonusPower;
    public CardColor color;
    public bool isElite;
    public bool isBoss;
}

public class CrossroadsChoice
{
    public CrossroadsNodeType nodeType;
    public string title;
    public string subtitle;
    public string rewardHint;
    public Color accentColor;
    public EncounterSetup encounter;
}

public class RunManager : MonoBehaviour
{
    private static RunManager instance;
    public static RunManager Instance
    {
        get
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<RunManager>();
                if (!instance)
                {
                    GameObject go = new GameObject("RunState");
                    instance = go.AddComponent<RunManager>();
                }
            }
            return instance;
        }
    }

    private readonly List<GameObject> _masterDeck = new List<GameObject>();
    private readonly List<GameObject> _rewardDeck = new List<GameObject>();
    private readonly List<EnemyData> _normalEnemies = new List<EnemyData>();
    private readonly List<EnemyData> _eliteEnemies = new List<EnemyData>();
    private readonly List<EnemyData> _bossEnemies = new List<EnemyData>();

    private int _playerCurrentHP;
    private int _playerMaxHP;
    private bool _hasSavedHealth;
    private int _encountersCleared;
    private int _currentFloor = 1;
    private int _totalFloors = 5;
    private EncounterSetup _activeEncounter;

    public IReadOnlyList<GameObject> MasterDeck => _masterDeck;
    public IReadOnlyList<GameObject> RewardDeck => _rewardDeck;
    public int PlayerCurrentHP => _playerCurrentHP;
    public int PlayerMaxHP => _playerMaxHP;
    public bool HasSavedHealth => _hasSavedHealth;
    public int EncountersCleared => _encountersCleared;
    public int CurrentFloor => _currentFloor;
    public int TotalFloors => _totalFloors;
    public EncounterSetup ActiveEncounter => _activeEncounter;

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ConfigurePools(
        IEnumerable<EnemyData> normalPool,
        IEnumerable<EnemyData> elitePool = null,
        IEnumerable<EnemyData> bossPool = null,
        int totalFloors = 5)
    {
        _normalEnemies.Clear();
        if (normalPool != null)
        {
            foreach (EnemyData e in normalPool)
            {
                if (e != null) _normalEnemies.Add(e);
            }
        }

        _eliteEnemies.Clear();
        if (elitePool != null)
        {
            foreach (EnemyData e in elitePool)
            {
                if (e != null) _eliteEnemies.Add(e);
            }
        }

        _bossEnemies.Clear();
        if (bossPool != null)
        {
            foreach (EnemyData e in bossPool)
            {
                if (e != null) _bossEnemies.Add(e);
            }
        }

        _totalFloors = Mathf.Max(2, totalFloors);
    }

    public void StartNewRun(
        IEnumerable<GameObject> startingDeck,
        int startingMaxHP,
        IEnumerable<GameObject> rewardDeck = null)
    {
        _masterDeck.Clear();
        if (startingDeck != null)
        {
            foreach (GameObject card in startingDeck)
            {
                if (card) _masterDeck.Add(card);
            }
        }

        if (rewardDeck != null)
        {
            SetRewardDeck(rewardDeck);
        }

        _playerMaxHP = Mathf.Max(1, startingMaxHP);
        _playerCurrentHP = _playerMaxHP;
        _hasSavedHealth = true;
        _encountersCleared = 0;
        _currentFloor = 1;
        _activeEncounter = null;
    }

    public void ResetRun()
    {
        _masterDeck.Clear();
        _hasSavedHealth = false;
        _encountersCleared = 0;
        _currentFloor = 1;
        _activeEncounter = null;
    }

    public void AdvanceFloor()
    {
        _currentFloor++;
    }

    public void EncounterCompleted()
    {
        _encountersCleared++;
        _currentFloor++;
    }

    public void SetActiveEncounter(EncounterSetup setup)
    {
        _activeEncounter = setup;
    }

    public void SavePlayerHealth(int current, int max)
    {
        _playerMaxHP = Mathf.Max(1, max);
        _playerCurrentHP = Mathf.Clamp(current, 0, _playerMaxHP);
        _hasSavedHealth = true;
    }

    public void HealPlayer(int amount)
    {
        if (amount <= 0) return;
        _playerCurrentHP = Mathf.Clamp(_playerCurrentHP + amount, 0, _playerMaxHP);
    }

    public void IncreaseMaxHealth(int amount)
    {
        if (amount <= 0) return;
        _playerMaxHP += amount;
        _playerCurrentHP = Mathf.Clamp(_playerCurrentHP + amount, 0, _playerMaxHP);
    }

    #region Encounter Scaling & Crossroads Generation

    public EncounterSetup BuildEncounterForFloor(int floor, bool isElite, bool isBoss)
    {
        List<EnemyData> pool = _normalEnemies;
        if (isBoss && _bossEnemies.Count > 0)
        {
            pool = _bossEnemies;
        }
        else if (isElite && _eliteEnemies.Count > 0)
        {
            pool = _eliteEnemies;
        }

        if (pool.Count == 0)
        {
            return null;
        }

        EnemyData chosen = pool[Random.Range(0, pool.Count)];

        // Scale HP and action power based on floor and tier without mutating EnemyData assets.
        float hpMultiplier = 1f + (floor - 1) * 0.18f;
        int bonusPower = (floor - 1) / 2;
        string displayName = chosen.enemyName;

        if (isBoss)
        {
            hpMultiplier *= 1.85f;
            bonusPower += 3;
            displayName = $"BOSS: {chosen.enemyName}";
        }
        else if (isElite)
        {
            hpMultiplier *= 1.4f;
            bonusPower += 2;
            displayName = $"ELITE {chosen.enemyName}";
        }
        else if (floor >= 3)
        {
            displayName = $"HARDENED {chosen.enemyName}";
        }

        return new EncounterSetup
        {
            baseEnemy = chosen,
            titleOverride = displayName,
            scaledMaxHealth = Mathf.Max(1, Mathf.RoundToInt(chosen.maxHealth * hpMultiplier)),
            flatBonusPower = bonusPower,
            color = chosen.color,
            isElite = isElite,
            isBoss = isBoss
        };
    }

    public List<CrossroadsChoice> RollCrossroadsChoices()
    {
        List<CrossroadsChoice> choices = new List<CrossroadsChoice>();

        // Final floor always leads to the Boss.
        if (_currentFloor >= _totalFloors)
        {
            EncounterSetup bossSetup = BuildEncounterForFloor(_currentFloor, false, true);
            choices.Add(new CrossroadsChoice
            {
                nodeType = CrossroadsNodeType.Boss,
                title = bossSetup != null ? bossSetup.titleOverride.ToUpperInvariant() : "FINAL BOSS",
                subtitle = bossSetup != null ? $"{bossSetup.scaledMaxHealth} HP  |  {bossSetup.color}" : "Final Encounter",
                rewardHint = "Victory awaits",
                accentColor = new Color(1f, 0.32f, 0.35f),
                encounter = bossSetup
            });
            return choices;
        }

        // Path 1: Standard Battle (always available).
        EncounterSetup normalSetup = BuildEncounterForFloor(_currentFloor, false, false);
        choices.Add(new CrossroadsChoice
        {
            nodeType = CrossroadsNodeType.StandardBattle,
            title = "SKIRMISH",
            subtitle = normalSetup != null
                ? $"{normalSetup.titleOverride}\n{normalSetup.scaledMaxHealth} HP  ({normalSetup.color})"
                : "Standard Enemy",
            rewardHint = "Reward: Card Draft",
            accentColor = new Color(0.45f, 0.65f, 1f),
            encounter = normalSetup
        });

        // Path 2: Elite Battle (available from Floor 2+).
        if (_currentFloor >= 2)
        {
            EncounterSetup eliteSetup = BuildEncounterForFloor(_currentFloor, true, false);
            choices.Add(new CrossroadsChoice
            {
                nodeType = CrossroadsNodeType.EliteBattle,
                title = "ELITE FOE",
                subtitle = eliteSetup != null
                    ? $"{eliteSetup.titleOverride}\n{eliteSetup.scaledMaxHealth} HP  ({eliteSetup.color})"
                    : "Dangerous Enemy",
                rewardHint = "Reward: +10 Max HP & Card Draft",
                accentColor = new Color(1f, 0.65f, 0.2f),
                encounter = eliteSetup
            });
        }

        // Path 3: Prism Shrine (Heal or Remove a Card, available from Floor 2+).
        if (_currentFloor >= 2)
        {
            int healAmount = Mathf.Max(10, Mathf.RoundToInt(_playerMaxHP * 0.3f));
            choices.Add(new CrossroadsChoice
            {
                nodeType = CrossroadsNodeType.PrismShrine,
                title = "PRISM SHRINE",
                subtitle = "A quiet sanctuary between fights.",
                rewardHint = $"Mend +{healAmount} HP or Purge 1 Card",
                accentColor = new Color(0.35f, 0.88f, 0.65f),
                encounter = null
            });
        }

        return choices;
    }

    #endregion

    #region Player Deck
    public void AddCardToDeck(GameObject card)
    {
        if (!card) return;
        _masterDeck.Add(card);
        Debug.Log($"RunState: Added {card.name} to deck : Total cards: {_masterDeck.Count}");
    }

    public bool RemoveCardFromDeck(GameObject card)
    {
        bool removed = _masterDeck.Remove(card);
        if (removed)
        {
            Debug.Log($"RunState: Removed {card.name} from deck : Total cards: {_masterDeck.Count}");
        }
        return removed;
    }

    public void EnsureDeckInit(IEnumerable<GameObject> defaultDeck)
    {
        if (_masterDeck.Count > 0 || defaultDeck == null) return;

        foreach (GameObject prefab in defaultDeck)
        {
            if (prefab)
            {
                _masterDeck.Add(prefab);
            }
        }
    }
    #endregion

    #region Reward deck
    public void SetRewardDeck(IEnumerable<GameObject> rewardDeck)
    {
        _rewardDeck.Clear();
        if (rewardDeck == null) return;

        foreach (GameObject card in rewardDeck)
        {
            if (card && !_rewardDeck.Contains(card))
            {
                _rewardDeck.Add(card);
            }
        }
    }

    public void AddToRewardDeck(GameObject card)
    {
        if (card && !_rewardDeck.Contains(card))
        {
            _rewardDeck.Add(card);
        }
    }

    public List<GameObject> RollCardRewards(int rewardCount = 3)
    {
        List<GameObject> rewards = new List<GameObject>(_rewardDeck);
        List<GameObject> selectedCards = new List<GameObject>();

        int pickedCards = Mathf.Min(rewardCount, rewards.Count);
        for (int i = 0; i < pickedCards; i++)
        {
            int index = Random.Range(0, rewards.Count);
            selectedCards.Add(rewards[index]);
            rewards.RemoveAt(index);
        }

        return selectedCards;
    }
    #endregion
}