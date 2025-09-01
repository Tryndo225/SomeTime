using UnityEngine;

public class CustomCursor : MonoBehaviour
{
    [SerializeField] private Texture2D cursorTex;
    [SerializeField] private Vector2 hotspot;

    private void Start()
    {
        if (hotspot == Vector2.zero && cursorTex)
            hotspot = new Vector2(cursorTex.width * 0.5f, cursorTex.height * 0.5f);
        Cursor.SetCursor(cursorTex, hotspot, CursorMode.Auto);
    }
}