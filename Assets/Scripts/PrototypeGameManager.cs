using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PrototypeGameManager : MonoBehaviour
{
    [Header("Board")]
    [SerializeField, Min(2)] private int gridW = 6;
    [SerializeField, Min(2)] private int gridH = 4;
    [SerializeField] private Vector2 tileSize = new Vector2(92f, 92f);

    [Header("Reaction")]
    [SerializeField, Min(0.05f)] private float reactionWindow = 0.3f;

    [Header("AI")]
    [SerializeField, Min(50f)] private float aiCursorSpeed = 520f;
    [SerializeField] private float aiThinkTimeMin = 0.35f;
    [SerializeField] private float aiThinkTimeMax = 1.1f;

    [Header("Word Bank")]
    [SerializeField] private List<string> wordBank = new List<string> { "APPLE", "RIVER", "STONE", "UNITY", "MOUSE", "LIGHT" };

    private readonly List<TileView> tiles = new List<TileView>();
    private readonly List<string> eventLog = new List<string>();
    private readonly System.Random rng = new System.Random();

    private Canvas canvas;
    private RectTransform boardRoot;
    private Text statusText;
    private GameObject answerPanel;
    private InputField answerInput;
    private CursorView playerCursor;
    private CursorView aiCursor;

    private string answerWord = string.Empty;
    private HashSet<char> answerLetters = new HashSet<char>();
    private TileView reactionTarget;
    private float reactionDeadline;
    private bool isRoundActive;
    private bool isAiBusy;

    private int reactionSuccessCount;
    private int reactionFailCount;

    private void OnValidate()
    {
        gridW = Mathf.Max(2, gridW);
        gridH = Mathf.Max(2, gridH);
        reactionWindow = Mathf.Max(0.05f, reactionWindow);
        aiThinkTimeMin = Mathf.Max(0.05f, aiThinkTimeMin);
        aiThinkTimeMax = Mathf.Max(aiThinkTimeMin, aiThinkTimeMax);
    }

    private void Start()
    {
        EnsureUiScaffold();
        StartRound();
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) && isRoundActive)
        {
            ToggleAnswerPanel(true);
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            StartRound();
        }

        if (reactionTarget != null && Time.time > reactionDeadline)
        {
            AddLog($"실패: 반응 시간 초과 ({reactionTarget.Letter})");
            reactionFailCount++;
            reactionTarget = null;
            UpdateStatus();
        }

        UpdatePlayerCursor();
    }

    private void StartRound()
    {
        StopAllCoroutines();
        isRoundActive = true;
        isAiBusy = false;
        reactionTarget = null;
        reactionSuccessCount = 0;
        reactionFailCount = 0;
        eventLog.Clear();
        BuildBoard();
        ToggleAnswerPanel(false);
        AddLog("새 라운드 시작: AI가 정답 글자를 가립니다. 0.3초 안에 클릭해서 되돌리세요.");
        StartCoroutine(AiLoop());
    }

    private void BuildBoard()
    {
        foreach (Transform child in boardRoot)
        {
            Destroy(child.gameObject);
        }
        tiles.Clear();

        answerWord = PickWord();
        answerLetters = answerWord.ToHashSet();

        int cellCount = gridW * gridH;
        var letters = new List<char>(cellCount);

        foreach (char c in answerLetters)
        {
            letters.Add(c);
        }

        while (letters.Count < cellCount)
        {
            letters.Add((char)('A' + rng.Next(0, 26)));
        }

        letters = letters.OrderBy(_ => rng.Next()).ToList();

        GridLayoutGroup layout = boardRoot.GetComponent<GridLayoutGroup>();
        layout.constraintCount = gridW;
        layout.cellSize = tileSize;

        Font builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
        for (int i = 0; i < cellCount; i++)
        {
            TileView tile = TileView.Create(boardRoot, builtin);
            tile.Initialize(i, letters[i]);
            tile.Clicked += HandleTileClicked;
            tiles.Add(tile);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(boardRoot);
        aiCursor.RectTransform.anchoredPosition = Vector2.zero;
        AddLog($"정답 단어 생성 완료: {answerWord}");
        UpdateStatus();
    }

    private IEnumerator AiLoop()
    {
        while (isRoundActive)
        {
            float wait = UnityEngine.Random.Range(aiThinkTimeMin, aiThinkTimeMax);
            yield return new WaitForSeconds(wait);

            if (!isRoundActive || isAiBusy || reactionTarget != null || answerPanel.activeSelf)
            {
                continue;
            }

            TileView target = ChooseAiFlipTarget();
            if (target == null)
            {
                AddLog("AI: 현재 뒤집을 수 있는 정답 글자 타일이 없습니다.");
                UpdateStatus();
                continue;
            }

            yield return MoveAiCursorTo(target.RectTransform);
            FlipByAi(target);
        }
    }

    private TileView ChooseAiFlipTarget()
    {
        List<TileView> candidates = tiles.Where(t => t.IsFaceUp && answerLetters.Contains(t.Letter)).ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[rng.Next(candidates.Count)];
    }

    private IEnumerator MoveAiCursorTo(RectTransform target)
    {
        isAiBusy = true;
        Vector2 goal = GetAnchoredPositionInBoard(target);

        while (Vector2.Distance(aiCursor.RectTransform.anchoredPosition, goal) > 1f)
        {
            aiCursor.RectTransform.anchoredPosition = Vector2.MoveTowards(
                aiCursor.RectTransform.anchoredPosition,
                goal,
                aiCursorSpeed * Time.deltaTime);
            yield return null;
        }

        aiCursor.RectTransform.anchoredPosition = goal;
        isAiBusy = false;
    }

    private Vector2 GetAnchoredPositionInBoard(RectTransform target)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            boardRoot,
            RectTransformUtility.WorldToScreenPoint(null, target.position),
            null,
            out local);
        return local;
    }

    private void FlipByAi(TileView target)
    {
        if (!isRoundActive || !target.IsFaceUp || !answerLetters.Contains(target.Letter))
        {
            return;
        }

        target.SetFaceUp(false);
        reactionTarget = target;
        reactionDeadline = Time.time + reactionWindow;

        AddLog($"AI Flip: {target.Letter} (반응 제한 {reactionWindow:0.00}s)");
        UpdateStatus();
    }

    private void HandleTileClicked(TileView tile)
    {
        if (!isRoundActive)
        {
            return;
        }

        if (reactionTarget == tile && Time.time <= reactionDeadline)
        {
            tile.SetFaceUp(true);
            reactionSuccessCount++;
            AddLog($"성공: {tile.Letter} 타일 되돌리기");
            reactionTarget = null;
            UpdateStatus();
            return;
        }

        AddLog($"클릭: {tile.Letter} (조건 불충족)");
        UpdateStatus();
    }

    private void SubmitAnswer()
    {
        if (!isRoundActive)
        {
            return;
        }

        string attempt = answerInput.text.Trim().ToUpperInvariant();
        bool correct = string.Equals(attempt, answerWord, StringComparison.OrdinalIgnoreCase);

        if (correct)
        {
            AddLog($"정답! 플레이어 승리 ({attempt})");
        }
        else
        {
            AddLog($"오답: {attempt} / 정답 공개: {answerWord}");
        }

        RevealAllTiles();
        isRoundActive = false;
        ToggleAnswerPanel(false);
        UpdateStatus();
    }

    private void RevealAllTiles()
    {
        foreach (TileView tile in tiles)
        {
            tile.SetFaceUp(true);
        }
    }

    private void ToggleAnswerPanel(bool visible)
    {
        answerPanel.SetActive(visible);
        if (visible)
        {
            answerInput.text = string.Empty;
            answerInput.ActivateInputField();
        }
    }

    private string PickWord()
    {
        int cellCount = gridW * gridH;
        List<string> filtered = wordBank
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .Select(w => w.Trim().ToUpperInvariant())
            .Where(w => w.All(char.IsLetter))
            .Where(w => w.Distinct().Count() <= cellCount)
            .ToList();

        if (filtered.Count == 0)
        {
            return "UNITY";
        }

        return filtered[rng.Next(filtered.Count)];
    }

    private void AddLog(string message)
    {
        eventLog.Insert(0, $"[{Time.time:0.00}] {message}");
        if (eventLog.Count > 10)
        {
            eventLog.RemoveAt(eventLog.Count - 1);
        }
    }

    private void UpdateStatus()
    {
        string state = isRoundActive ? "진행 중" : "라운드 종료";
        string reaction = reactionTarget == null
            ? "없음"
            : $"{reactionTarget.Letter}, 남은 시간 {Mathf.Max(0, reactionDeadline - Time.time):0.00}s";

        statusText.text =
            "Two Cursors Word Flip (Test Mode)\n" +
            $"상태: {state} | 정답 길이: {answerWord.Length} | 정답 글자 수: {answerLetters.Count}\n" +
            $"Reaction Target: {reaction}\n" +
            $"반응 성공/실패: {reactionSuccessCount}/{reactionFailCount}\n" +
            "조작: 마우스 클릭(리액션), Enter(정답 입력), R(새 라운드)\n" +
            string.Join("\n", eventLog);
    }

    private void UpdatePlayerCursor()
    {
        if (canvas == null)
        {
            return;
        }

        RectTransform canvasRect = (RectTransform)canvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out Vector2 localPoint);

        playerCursor.RectTransform.anchoredPosition = localPoint;
    }

    private void EnsureUiScaffold()
    {
        EnsureEventSystem();
        EnsureCamera();

        canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        Cursor.visible = false;

        Font builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject statusGo = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
        statusGo.transform.SetParent(canvas.transform, false);
        statusText = statusGo.GetComponent<Text>();
        statusText.font = builtin;
        statusText.fontSize = 24;
        statusText.alignment = TextAnchor.UpperLeft;
        statusText.color = Color.white;
        RectTransform statusRect = (RectTransform)statusGo.transform;
        statusRect.anchorMin = new Vector2(0f, 1f);
        statusRect.anchorMax = new Vector2(1f, 1f);
        statusRect.pivot = new Vector2(0.5f, 1f);
        statusRect.sizeDelta = new Vector2(0f, 300f);
        statusRect.anchoredPosition = new Vector2(0f, -10f);

        GameObject boardGo = new GameObject("Board", typeof(RectTransform), typeof(GridLayoutGroup));
        boardGo.transform.SetParent(canvas.transform, false);
        boardRoot = (RectTransform)boardGo.transform;
        boardRoot.anchorMin = new Vector2(0.5f, 0.4f);
        boardRoot.anchorMax = new Vector2(0.5f, 0.4f);
        boardRoot.pivot = new Vector2(0.5f, 0.5f);
        boardRoot.sizeDelta = new Vector2(800f, 500f);

        GridLayoutGroup layout = boardGo.GetComponent<GridLayoutGroup>();
        layout.spacing = new Vector2(8f, 8f);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;

        BuildAnswerPanel(builtin);

        playerCursor = CursorView.Create(canvas.transform, new Color(0.2f, 1f, 0.25f, 0.9f), "PlayerCursor");
        aiCursor = CursorView.Create(boardRoot, new Color(1f, 0.4f, 0.2f, 0.95f), "AICursor");
    }

    private void BuildAnswerPanel(Font font)
    {
        answerPanel = new GameObject("AnswerPanel", typeof(RectTransform), typeof(Image));
        answerPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = (RectTransform)answerPanel.transform;
        panelRect.anchorMin = new Vector2(0.5f, 0.07f);
        panelRect.anchorMax = new Vector2(0.5f, 0.07f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(680f, 90f);
        answerPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        GameObject inputGo = new GameObject("AnswerInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        inputGo.transform.SetParent(answerPanel.transform, false);

        RectTransform inputRect = (RectTransform)inputGo.transform;
        inputRect.anchorMin = new Vector2(0.02f, 0.15f);
        inputRect.anchorMax = new Vector2(0.72f, 0.85f);
        inputRect.offsetMin = Vector2.zero;
        inputRect.offsetMax = Vector2.zero;
        inputGo.GetComponent<Image>().color = Color.white;

        GameObject placeholderGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
        placeholderGo.transform.SetParent(inputGo.transform, false);
        Text placeholder = placeholderGo.GetComponent<Text>();
        placeholder.font = font;
        placeholder.text = "정답 단어를 입력하세요";
        placeholder.fontStyle = FontStyle.Italic;
        placeholder.color = new Color(0.5f, 0.5f, 0.5f, 1f);

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(inputGo.transform, false);
        Text text = textGo.GetComponent<Text>();
        text.font = font;
        text.text = string.Empty;
        text.color = Color.black;

        foreach (RectTransform child in inputGo.transform)
        {
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.offsetMin = new Vector2(10f, 6f);
            child.offsetMax = new Vector2(-10f, -7f);
        }

        answerInput = inputGo.GetComponent<InputField>();
        answerInput.textComponent = text;
        answerInput.placeholder = placeholder;
        answerInput.onEndEdit.AddListener(OnAnswerEndEdit);

        GameObject buttonGo = new GameObject("SubmitButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(answerPanel.transform, false);

        RectTransform buttonRect = (RectTransform)buttonGo.transform;
        buttonRect.anchorMin = new Vector2(0.75f, 0.15f);
        buttonRect.anchorMax = new Vector2(0.98f, 0.85f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        buttonGo.GetComponent<Image>().color = new Color(0.25f, 0.7f, 0.95f, 1f);

        Button submitButton = buttonGo.GetComponent<Button>();
        submitButton.onClick.AddListener(SubmitAnswer);

        GameObject buttonTextGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        buttonTextGo.transform.SetParent(buttonGo.transform, false);
        Text buttonText = buttonTextGo.GetComponent<Text>();
        buttonText.font = font;
        buttonText.text = "제출";
        buttonText.alignment = TextAnchor.MiddleCenter;
        buttonText.color = Color.white;

        RectTransform buttonTextRect = (RectTransform)buttonTextGo.transform;
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        answerPanel.SetActive(false);
    }

    private void OnAnswerEndEdit(string value)
    {
        if (answerPanel.activeSelf && Input.GetKeyDown(KeyCode.Return))
        {
            SubmitAnswer();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    private void EnsureCamera()
    {
        if (Camera.main == null)
        {
            GameObject camGo = new GameObject("Main Camera", typeof(Camera));
            Camera camera = camGo.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.09f, 0.11f, 0.16f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
        }
    }
}
