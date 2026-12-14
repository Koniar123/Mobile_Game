using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minigierka "Garden Rush" na dni, kiedy nie da się wyjść z domu: łączenie kwiatów w trójki.
// Klikasz kwiat, potem sąsiedni - zamieniają się miejscami. 3+ takie same w linii znikają,
// nowe spadają z góry (kaskady = combo). 4+ w linii czyści cały rząd/kolumnę.
// Chwasty nie pasują do niczego - znikają, gdy obok nich coś ułożysz (bonus).
public class MiniGame : MonoBehaviour
{
    [SerializeField] Button[] cells;               // pierwsza komórka służy jako wzór planszy
    [SerializeField] Image[] cellIcons;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text timeText;            // tu pokazujemy liczbę ruchów
    [SerializeField] TMP_Text infoText;
    [SerializeField] Button startButton;
    [SerializeField] TMP_Text startButtonText;
    [SerializeField] Button closeButton;
    [SerializeField] Sprite weedSprite;

    [Header("Zasady")]
    [SerializeField] int size = 6;
    [SerializeField] int kinds = 5;
    [SerializeField] int movesPerGame = 25;
    [Range(0, 1)] [SerializeField] float weedChance = 0.06f;
    [SerializeField] int rewardedPlaysPerDay = 3;
    [SerializeField] int seedScore = 800;          // szansa 50% na nasiono
    [SerializeField] int sureSeedScore = 1200;     // nasiono na pewno
    [SerializeField] int rareSeedScore = 1800;     // rzadsze nasiono

    const int Empty = -1, Weed = 99;
    const float CellSize = 118f, Spacing = 6f, Step = CellSize + Spacing;

    static readonly Color CellColor = new Color32(0xF1, 0xE2, 0xC6, 255);
    static readonly Color SelectedColor = new Color32(0xFF, 0xC9, 0x3C, 255);
    static readonly Color WeedColor = new Color32(0x9C, 0x7A, 0x55, 255);
    static readonly Color HintColor = new Color32(0xFF, 0xE3, 0x8F, 255);

    int[,] grid;
    Button[,] buttons;
    Image[,] icons, backgrounds;
    Sprite[] kindSprites;
    bool built, playing, busy;
    int score, movesLeft, combo;
    Vector2Int selected = new Vector2Int(-1, -1);
    float idleTimer;
    FarmManager farm;

    int PlaysLeft => rewardedPlaysPerDay -
        (farm.Data.miniGameDay == GameClock.Today ? farm.Data.miniGamePlays : 0);

    void Awake()
    {
        startButton.onClick.AddListener(StartGame);
        closeButton.onClick.AddListener(Close);
    }

    // ---------------- PLANSZA ----------------

    void BuildBoard()
    {
        if (built) return;
        built = true;

        var board = cells[0].transform.parent;
        var layout = board.GetComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(CellSize, CellSize);
        layout.spacing = new Vector2(Spacing, Spacing);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = size;

        for (int i = 1; i < cells.Length; i++)
        {
            cells[i].gameObject.SetActive(false);
            Destroy(cells[i].gameObject);
        }

        grid = new int[size, size];
        buttons = new Button[size, size];
        icons = new Image[size, size];
        backgrounds = new Image[size, size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var b = x == 0 && y == 0 ? cells[0] : Instantiate(cells[0], board);
            b.name = $"Tile{x}_{y}";
            b.onClick.RemoveAllListeners();
            int cx = x, cy = y;
            b.onClick.AddListener(() => OnTap(cx, cy));
            var icon = b.transform.Find("Icon").GetComponent<Image>();
            var irt = icon.rectTransform;
            irt.offsetMin = new Vector2(8, 8);
            irt.offsetMax = new Vector2(-8, -8);
            buttons[x, y] = b;
            icons[x, y] = icon;
            backgrounds[x, y] = (Image)b.targetGraphic;
        }

        // Kwiaty do układania: najpierw pospolite, potem reszta, każdy z innym obrazkiem.
        var list = new List<Sprite>();
        foreach (var f in farm.Database.flowers)
            if (f != null && f.icon != null && f.rarity == FlowerRarity.Pospolity && list.Count < kinds) list.Add(f.icon);
        foreach (var f in farm.Database.flowers)
            if (f != null && f.icon != null && !list.Contains(f.icon) && list.Count < kinds) list.Add(f.icon);
        kindSprites = list.ToArray();
        kinds = kindSprites.Length;
    }

    public void Open()
    {
        farm = FarmManager.Instance;
        gameObject.SetActive(true);
        BuildBoard();
        playing = false;
        busy = false;
        FillBoard();
        RefreshAll();
        startButton.gameObject.SetActive(true);
        startButtonText.text = L.T("Play");
        scoreText.text = L.F("Best: {0}", farm.Data.miniGameBest);
        timeText.text = L.F("Moves: {0}", movesPerGame);
        infoText.text = L.T("Swap neighbouring flowers to make 3 in a row!\n4+ clears a whole line. Clear weeds for bonus.") + "\n"
                        + GoalsText() + "\n" + RewardsLeftText();
    }

    public void Close()
    {
        StopAllCoroutines();
        if (playing) EndGame();
        busy = false;
        gameObject.SetActive(false);
    }

    string GoalsText() => L.F("Goals: {0} = seed chance, {1} = seed, {2} = rare seed", seedScore, sureSeedScore, rareSeedScore);

    string RewardsLeftText() => PlaysLeft > 0
        ? L.F("Rewarded games left today: {0}", PlaysLeft)
        : L.T("No more rewards today - but you can still play for fun!");

    void StartGame()
    {
        StopAllCoroutines();
        playing = true;
        busy = false;
        score = 0;
        combo = 0;
        movesLeft = movesPerGame;
        selected = new Vector2Int(-1, -1);
        FillBoard();
        RefreshAll();
        startButton.gameObject.SetActive(false);
        infoText.text = GoalsText();
        UpdateTexts();
    }

    // Losowe kwiaty, ale bez gotowych trójek na starcie i z co najmniej jednym możliwym ruchem.
    void FillBoard()
    {
        do
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int k;
                do k = Random.Range(0, kinds);
                while ((x >= 2 && grid[x - 1, y] == k && grid[x - 2, y] == k) ||
                       (y >= 2 && grid[x, y - 1] == k && grid[x, y - 2] == k));
                grid[x, y] = k;
            }
        } while (!HasPossibleMove());
    }

    // ---------------- RUCHY ----------------

    void OnTap(int x, int y)
    {
        if (!playing || busy) return;
        if (idleTimer > 6f) RefreshAll();   // zgaś podpowiedź
        idleTimer = 0;
        var p = new Vector2Int(x, y);

        if (selected.x < 0) { Select(p); return; }
        if (selected == p) { Select(new Vector2Int(-1, -1)); return; }

        if (Mathf.Abs(selected.x - x) + Mathf.Abs(selected.y - y) == 1)
        {
            var a = selected;
            Select(new Vector2Int(-1, -1));
            StartCoroutine(TrySwap(a, p));
        }
        else Select(p);
    }

    void Select(Vector2Int p)
    {
        if (selected.x >= 0) PaintCell(selected.x, selected.y);
        selected = p;
        if (p.x >= 0) backgrounds[p.x, p.y].color = SelectedColor;
    }

    IEnumerator TrySwap(Vector2Int a, Vector2Int b)
    {
        busy = true;
        yield return AnimateSwap(a, b);
        Swap(a, b);

        if (FindMatches(out _).Count == 0)
        {
            // Nic się nie ułożyło - wracamy na miejsce, ruch się nie liczy.
            yield return AnimateSwap(a, b);
            Swap(a, b);
            busy = false;
            yield break;
        }

        movesLeft--;
        combo = 0;
        UpdateTexts();
        yield return Resolve();

        if (movesLeft <= 0) { EndGame(); busy = false; yield break; }
        if (!HasPossibleMove())
        {
            infoText.text = L.T("No moves left - shuffling!");
            yield return new WaitForSeconds(0.5f);
            FillBoard();
            RefreshAll();
        }
        busy = false;
    }

    void Swap(Vector2Int a, Vector2Int b)
    {
        (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
        PaintCell(a.x, a.y);
        PaintCell(b.x, b.y);
    }

    // Kasujemy dopasowania, dosypujemy kwiaty i powtarzamy, dopóki coś się układa (kaskady).
    IEnumerator Resolve()
    {
        var clear = FindMatches(out var lines);
        while (clear.Count > 0)
        {
            combo++;

            // 4+ w linii: znika cały rząd albo kolumna.
            foreach (var line in lines)
                for (int i = 0; i < size; i++)
                    clear.Add(line.horizontal ? new Vector2Int(i, line.index) : new Vector2Int(line.index, i));

            // Chwasty obok ułożonych kwiatów też znikają.
            int weeds = 0;
            var extra = new List<Vector2Int>();
            foreach (var c in clear)
                foreach (var n in Neighbours(c))
                    if (grid[n.x, n.y] == Weed && !clear.Contains(n) && !extra.Contains(n)) extra.Add(n);
            foreach (var c in clear) if (grid[c.x, c.y] == Weed) weeds++;
            weeds += extra.Count;
            foreach (var e in extra) clear.Add(e);

            int points = (clear.Count * 10 + weeds * 40) * combo;
            GameFeel.Play(Sfx.Match);
            if (combo > 1) GameFeel.Haptic(10 + 5 * Mathf.Min(combo, 4));
            score += points;
            UpdateTexts();
            StartCoroutine(Pulse(scoreText.transform));

            string msg = lines.Count > 0 ? L.T("Line blast!") + " " : "";
            if (weeds > 0) msg += L.F("Weeds pulled: {0}!", weeds) + " ";
            if (combo > 1) msg += L.F("Combo x{0}!", combo);
            infoText.text = msg.Length > 0 ? $"<color={Theme.AccentHex}>{msg} +{points}</color>" : $"+{points}";

            yield return AnimateClear(clear);
            foreach (var c in clear) grid[c.x, c.y] = Empty;
            yield return DropAndRefill();
            clear = FindMatches(out lines);
        }
    }

    struct Line { public bool horizontal; public int index; }

    HashSet<Vector2Int> FindMatches(out List<Line> longLines)
    {
        var result = new HashSet<Vector2Int>();
        longLines = new List<Line>();

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size;)
        {
            int k = grid[x, y], run = 1;
            while (x + run < size && grid[x + run, y] == k) run++;
            if (k >= 0 && k != Weed && run >= 3)
            {
                for (int i = 0; i < run; i++) result.Add(new Vector2Int(x + i, y));
                if (run >= 4) longLines.Add(new Line { horizontal = true, index = y });
            }
            x += run;
        }

        for (int x = 0; x < size; x++)
        for (int y = 0; y < size;)
        {
            int k = grid[x, y], run = 1;
            while (y + run < size && grid[x, y + run] == k) run++;
            if (k >= 0 && k != Weed && run >= 3)
            {
                for (int i = 0; i < run; i++) result.Add(new Vector2Int(x, y + i));
                if (run >= 4) longLines.Add(new Line { horizontal = false, index = x });
            }
            y += run;
        }
        return result;
    }

    IEnumerable<Vector2Int> Neighbours(Vector2Int c)
    {
        if (c.x > 0) yield return new Vector2Int(c.x - 1, c.y);
        if (c.x < size - 1) yield return new Vector2Int(c.x + 1, c.y);
        if (c.y > 0) yield return new Vector2Int(c.x, c.y - 1);
        if (c.y < size - 1) yield return new Vector2Int(c.x, c.y + 1);
    }

    bool HasPossibleMove() => FindPossibleMove(out _, out _);

    bool FindPossibleMove(out Vector2Int a, out Vector2Int b)
    {
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            a = new Vector2Int(x, y);
            foreach (var n in new[] { new Vector2Int(x + 1, y), new Vector2Int(x, y + 1) })
            {
                if (n.x >= size || n.y >= size) continue;
                (grid[x, y], grid[n.x, n.y]) = (grid[n.x, n.y], grid[x, y]);
                bool ok = FindMatches(out _).Count > 0;
                (grid[x, y], grid[n.x, n.y]) = (grid[n.x, n.y], grid[x, y]);
                if (ok) { b = n; return true; }
            }
        }
        a = b = Vector2Int.zero;
        return false;
    }

    // ---------------- ANIMACJE ----------------

    IEnumerator AnimateSwap(Vector2Int a, Vector2Int b)
    {
        var ra = icons[a.x, a.y].rectTransform;
        var rb = icons[b.x, b.y].rectTransform;
        var d = new Vector2((b.x - a.x) * Step, -(b.y - a.y) * Step);
        for (float t = 0; t < 1; t += Time.deltaTime / 0.12f)
        {
            ra.anchoredPosition = d * t;
            rb.anchoredPosition = -d * t;
            yield return null;
        }
        ra.anchoredPosition = Vector2.zero;
        rb.anchoredPosition = Vector2.zero;
    }

    IEnumerator AnimateClear(HashSet<Vector2Int> clear)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / 0.15f)
        {
            foreach (var c in clear) icons[c.x, c.y].rectTransform.localScale = Vector3.one * (1 + 0.3f * t) * (1 - t);
            yield return null;
        }
        foreach (var c in clear)
        {
            icons[c.x, c.y].rectTransform.localScale = Vector3.one;
            icons[c.x, c.y].enabled = false;
        }
    }

    IEnumerator DropAndRefill()
    {
        var fall = new int[size, size];
        for (int x = 0; x < size; x++)
        {
            int write = size - 1;
            for (int y = size - 1; y >= 0; y--)
            {
                if (grid[x, y] == Empty) continue;
                if (write != y)
                {
                    grid[x, write] = grid[x, y];
                    grid[x, y] = Empty;
                    fall[x, write] = write - y;
                }
                write--;
            }
            int missing = write + 1;
            for (int y = write; y >= 0; y--)
            {
                grid[x, y] = Random.value < weedChance ? Weed : Random.Range(0, kinds);
                fall[x, y] = missing;
            }
        }

        RefreshAll();
        for (float t = 0; t < 1; t += Time.deltaTime / 0.22f)
        {
            float e = 1 - (1 - t) * (1 - t);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (fall[x, y] > 0) icons[x, y].rectTransform.anchoredPosition = new Vector2(0, fall[x, y] * Step * (1 - e));
            yield return null;
        }
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            icons[x, y].rectTransform.anchoredPosition = Vector2.zero;
    }

    IEnumerator Pulse(Transform t)
    {
        for (float a = 0; a < 1; a += Time.deltaTime / 0.2f)
        {
            t.localScale = Vector3.one * (1 + 0.15f * Mathf.Sin(a * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    void Update()
    {
        // Po kilku sekundach bez ruchu podpowiadamy możliwą zamianę.
        if (!playing || busy) return;
        idleTimer += Time.deltaTime;
        if (idleTimer > 6f && FindPossibleMove(out var a, out var b))
        {
            float blink = Mathf.PingPong(Time.time * 2f, 1f);
            foreach (var p in new[] { a, b })
                if (p != selected) backgrounds[p.x, p.y].color = Color.Lerp(CellColor, HintColor, blink);
        }
    }

    // ---------------- WYŚWIETLANIE ----------------

    void RefreshAll()
    {
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            PaintCell(x, y);
    }

    void PaintCell(int x, int y)
    {
        int k = grid[x, y];
        var icon = icons[x, y];
        icon.enabled = k != Empty;
        if (k == Weed) icon.sprite = weedSprite;
        else if (k >= 0) icon.sprite = kindSprites[k];
        icon.rectTransform.localScale = Vector3.one;
        backgrounds[x, y].color = k == Weed ? WeedColor : CellColor;
    }

    void UpdateTexts()
    {
        scoreText.text = L.F("Score: {0}", score);
        timeText.text = L.F("Moves: {0}", movesLeft);
    }

    // ---------------- KONIEC GRY ----------------

    void EndGame()
    {
        playing = false;
        startButton.gameObject.SetActive(true);
        startButtonText.text = L.T("Play again");

        var d = farm.Data;
        bool record = score > d.miniGameBest;
        if (record) d.miniGameBest = score;
        if (record) GameFeel.Play(Sfx.LevelUp, true);
        string result = record ? $"<color={Theme.AccentHex}>" + L.F("New record: {0} points!", score) + "</color>"
                               : L.F("Score: {0} (best {1})", score, d.miniGameBest);

        if (PlaysLeft > 0)
        {
            if (d.miniGameDay != GameClock.Today) { d.miniGameDay = GameClock.Today; d.miniGamePlays = 0; }
            d.miniGamePlays++;

            bool win = score >= sureSeedScore || (score >= seedScore && Random.value < 0.5f);
            int tier = score >= rareSeedScore ? 2 : 0;
            if (win && ExpeditionManager.Instance != null)
            {
                var seed = ExpeditionManager.Instance.PickFlower(tier);
                if (seed != null)
                {
                    farm.AddItem(seed.id, ItemType.Nasiono, 1);
                    result += "\n" + L.F("You won a {0} seed!", L.Name(seed));
                    GameFeel.Play(Sfx.Seed, true);
                }
            }
            else if (score >= seedScore) result += "\n" + L.T("No seed this time - so close!");
            else result += "\n" + L.F("Reach {0} points for a chance to win a seed.", seedScore);
        }
        infoText.text = result + "\n" + RewardsLeftText();
        scoreText.text = L.F("Score: {0}", score);
        farm.Changed();
        farm.Save();
    }
}
