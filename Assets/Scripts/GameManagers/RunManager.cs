using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RunManager : MonoBehaviour
{
    private static RunManager instance;
    public static RunManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<RunManager>();
                if (instance == null)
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

    private int _playerCurrentHP;
    private int _playerMaxHP;
    private bool _hasSavedHealth;
    private int _encountersCleared;
    
    public IReadOnlyList<GameObject> MasterDeck => _masterDeck;
    public IReadOnlyList<GameObject> RewardDeck => _rewardDeck;
    public int PlayerCurrentHP => _playerCurrentHP;
    public int PlayerMaxHP => _playerMaxHP;
    public bool HasSavedHealth => _hasSavedHealth;
    public int EncountersCleared => _encountersCleared;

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
    
    public void StartNewRun(IEnumerable<GameObject> startingDeck, 
        int startingMaxHP, IEnumerable<GameObject> rewardDeck = null)
    {
        _masterDeck.Clear();
        if (startingDeck != null)
        {
            foreach (GameObject card in startingDeck)
            {
                if (card)
                {
                    _masterDeck.Add(card);
                }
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
    }
    
    public void ResetRun()
    {
        _masterDeck.Clear();
        _hasSavedHealth = false;
        _encountersCleared = 0;
    }

    public void EncounterCompleted()
    {
        _encountersCleared++;
    }
    
    public void SavePlayerHealth(int current, int max)
    {
        _playerMaxHP = Mathf.Max(1, max);
        _playerCurrentHP = Mathf.Clamp(current, 0, _playerMaxHP);
        _hasSavedHealth = true;
    }

    #region Player Deck
    public void AddCardToDeck(GameObject card)
    {
        if (!card)
        {
            return;
        }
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

    //Load a deck if there is no master deck (like if we run a fight directly from editor)
    public void EnsureDeckInit(IEnumerable<GameObject> defaultDeck)
    {
        if (_masterDeck.Count > 0 || defaultDeck == null)
        {
            return;
        }

        foreach (GameObject prefab in defaultDeck)
        {
            if (prefab != null)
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
        if (rewardDeck == null)
        {
            return;
        }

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
