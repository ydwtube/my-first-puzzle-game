using UnityEngine;
using UnityEngine.UI;

public class CursorView : MonoBehaviour
{
    [SerializeField] private Image icon;

    public RectTransform RectTransform => (RectTransform)transform;

    public static CursorView Create(Transform parent, Color color, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(26f, 26f);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        var view = go.AddComponent<CursorView>();
        view.icon = image;
        return view;
    }
}
