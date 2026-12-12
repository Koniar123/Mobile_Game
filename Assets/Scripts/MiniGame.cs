using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minigierka "Garden Rush" na dni, kiedy nie da się wyjść z domu.
// Na planszy 3x3 wyskakują kwiaty i chwasty: klikasz kwiaty, zanim zwiędną, i omijasz chwasty.
// Kilka pierwszych gier dziennie daje trochę płatków i szansę na nasiono.
public class MiniGame : MonoBehaviour
{
    [SerializeField] Button[] cells;
    [SerializeField] Image[] cellIcons;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text timeText;
    [SerializeField] TMP_Text infoText;
    [SerializeField] Button startButton;
    [SerializeField] TMP_Text startButtonText;
    [SerializeField] Button closeButton;
    [SerializeField] Sprite weedSprite;

    [Header("Zasady")]
    [SerializeField] float duration = 30f;
    [SerializeField] int rewardedPlaysPerDay = 3;
    [SerializeField] int pointsPerPetal = 20;
    [SerializeField] int maxPetalsPerGame = 2;
    [SerializeField] int seedScore = 40;           // od tylu punktów jest szansa na nasiono
    [Range(0, 1)] [SerializeField] float seedChance = 0.35f;

    enum Cell { Empty, Flower, Rare, Weed }

    static readonly Color CellColor = new Color32(0x2B, 0x3F, 0x6B, 255);
    static readonly Color WeedColor = new Color32(0x5A, 0x3A, 0x2A, 255);
    static readonly Color RareColor = new Color32(0x9B, 0x5D, 0xE5, 255);

    Cell[] state;
    float[] expires;
    bool playing;
    float timeLeft, spawnTimer;
    int score;
    FarmManager farm;
    readonly List<int> free = new List<int>();

    int PlaysLeft => rewardedPlaysPerDay -
        (farm.Data.miniGameDay == GameClock.Today ? farm.Data.miniGamePlays : 0);

    void Awake()
    {
        state = new Cell[cells.Length];
        expires = new float[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            cells[i].onClick.AddListener(() => Tap(index));
        }
        startButton.onClick.AddListener(StartGame);
        closeButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        farm = FarmManager.Instance;
        gameObject.SetActive(true);
        playing = false;
        score = 0;
        ClearCells();
        startButton.gameObject.SetActive(true);
        startButtonText.text = "Play";
        timeText.text = $"{Mathf.RoundToInt(duration)}s";
        scoreText.text = $"Best: {farm.Data.miniGameBest}";
        infoText.text = "Tap the flowers before they wilt!\nRare flowers = 3 points. Weeds = -3.\n" + RewardsLeftText();
    }

    public void Close()
    {
        if (playing) EndGame();
        gameObject.SetActive(false);
    }

    string RewardsLeftText() => PlaysLeft > 0
        ? $"Rewarded games left today: {PlaysLeft}"
        : "No more rewards today - but you can still play for fun!";

    void StartGame()
    {
        playing = true;
        score = 0;
        timeLeft = duration;
        spawnTimer = 0.3f;
        ClearCells();
        startButton.gameObject.SetActive(false);
        infoText.text = "";
        UpdateTexts();
    }

    void Update()
    {
        if (!playing) return;

        float dt = Time.deltaTime;
        timeLeft -= dt;
        float difficulty = 1f - Mathf.Clamp01(timeLeft / duration);   // 0 na starcie, 1 na końcu

        for (int i = 0; i < cells.Length; i++)
            if (state[i] != Cell.Empty && Time.time >= expires[i]) SetCell(i, Cell.Empty, null);

        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            Spawn(difficulty);
            spawnTimer = Mathf.Lerp(0.75f, 0.35f, difficulty);
        }

        if (timeLeft <= 0) EndGame();
        else UpdateTexts();
    }

    void Spawn(float difficulty)
    {
        free.Clear();
        for (int i = 0; i < cells.Length; i++) if (state[i] == Cell.Empty) free.Add(i);
        if (free.Count == 0) return;
        int cell = free[Random.Range(0, free.Count)];

        float r = Random.value;
        float weedChance = 0.2f + 0.12f * difficulty;
        Cell type = r < weedChance ? Cell.Weed : r < weedChance + 0.12f ? Cell.Rare : Cell.Flower;

        Sprite sprite = weedSprite;
        if (type != Cell.Weed)
        {
            var pool = farm.Database.flowers.FindAll(f => f != null && f.icon != null &&
                (type == Cell.Rare ? f.rarity != FlowerRarity.Pospolity : f.rarity == FlowerRarity.Pospolity));
            if (pool.Count > 0) sprite = pool[Random.Range(0, pool.Count)].icon;
        }

        SetCell(cell, type, sprite);
        expires[cell] = Time.time + Mathf.Lerp(1.4f, 0.8f, difficulty);
    }

    void Tap(int i)
    {
        if (!playing) return;
        switch (state[i])
        {
            case Cell.Flower: score += 1; break;
            case Cell.Rare: score += 3; break;
            case Cell.Weed: score = Mathf.Max(0, score - 3); break;
            default: return;
        }
        SetCell(i, Cell.Empty, null);
        UpdateTexts();
    }

    void EndGame()
    {
        playing = false;
        ClearCells();
        startButton.gameObject.SetActive(true);
        startButtonText.text = "Play again";

        var d = farm.Data;
        bool record = score > d.miniGameBest;
        if (record) d.miniGameBest = score;
        string result = record ? $"New record: {score} points!" : $"Score: {score} (best {d.miniGameBest})";

        if (PlaysLeft > 0)
        {
            if (d.miniGameDay != GameClock.Today) { d.miniGameDay = GameClock.Today; d.miniGamePlays = 0; }
            d.miniGamePlays++;

            int petals = Mathf.Min(maxPetalsPerGame, score / pointsPerPetal);
            if (petals > 0) farm.AddPetals(petals);
            result += petals > 0 ? $"\n+{petals} petals" : "\nScore 20+ points to earn petals.";

            if (score >= seedScore && Random.value < seedChance && ExpeditionManager.Instance != null)
            {
                var seed = ExpeditionManager.Instance.PickFlower(0);
                if (seed != null)
                {
                    farm.AddItem(seed.id, ItemType.Nasiono, 1);
                    result += $"\nBonus: {seed.displayName} seed!";
                }
            }
        }
        infoText.text = result + "\n" + RewardsLeftText();
        scoreText.text = $"Score: {score}";
        timeText.text = "0s";
        farm.Changed();
        farm.Save();
    }

    void UpdateTexts()
    {
        scoreText.text = $"Score: {score}";
        timeText.text = $"{Mathf.CeilToInt(Mathf.Max(0, timeLeft))}s";
    }

    void ClearCells()
    {
        for (int i = 0; i < cells.Length; i++) SetCell(i, Cell.Empty, null);
    }

    void SetCell(int i, Cell type, Sprite sprite)
    {
        state[i] = type;
        var icon = cellIcons[i];
        icon.enabled = type != Cell.Empty;
        if (sprite != null) icon.sprite = sprite;
        cells[i].targetGraphic.color = type == Cell.Weed ? WeedColor : type == Cell.Rare ? RareColor : CellColor;
    }
}
