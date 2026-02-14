using System;
using UnityEngine;
using UnityEngine.UI;

public class TileView : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Text letterText;
    [SerializeField] private Button button;

    private bool isFaceUp = true;

    public int Index { get; private set; }
    public char Letter { get; private set; }
    public bool IsFaceUp => isFaceUp;
    public RectTransform RectTransform => (RectTransform)transform;

    public event Action<TileView> Clicked;

    public void Initialize(int index, char letter)
    {
        Index = index;
        Letter = letter;
        letterText.text = letter.ToString();
        SetFaceUp(true);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => Clicked?.Invoke(this));
    }

    public void SetFaceUp(bool faceUp)
    {
        isFaceUp = faceUp;
        letterText.enabled = faceUp;
        background.color = faceUp ? new Color(0.9f, 0.95f, 1f, 1f) : new Color(0.2f, 0.25f, 0.35f, 1f);
    }

    public static TileView Create(Transform parent, Font font)
    {
        var root = new GameObject("Tile", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        root.transform.SetParent(parent, false);

        var image = root.GetComponent<Image>();
        image.raycastTarget = true;

        var textGo = new GameObject("Letter", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(root.transform, false);
        var text = textGo.GetComponent<Text>();
        text.alignment = TextAnchor.MiddleCenter;
        text.font = font;
        text.fontSize = 34;
        text.color = new Color(0.08f, 0.1f, 0.2f, 1f);
        text.raycastTarget = false;

        var textRect = (RectTransform)textGo.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var tile = root.AddComponent<TileView>();
        tile.background = image;
        tile.letterText = text;
        tile.button = root.GetComponent<Button>();

        return tile;
    }
}
