using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class ScrollFog : MonoBehaviour
{
    [SerializeField] private List<GameObject> fog;
    [SerializeField] private float scrollSpeed;

    void Update()
    {
        foreach(GameObject go in fog)
        {
            go.transform.position += Vector3.right * Time.deltaTime * scrollSpeed;

            float bounds = Camera.main.WorldToViewportPoint(go.GetComponent<SpriteRenderer>().bounds.max).x - Camera.main.WorldToViewportPoint(go.GetComponent<SpriteRenderer>().bounds.min).x;

            if (scrollSpeed > 0 && Camera.main.WorldToViewportPoint(go.transform.position).x - (bounds / 2) > 1)
            {
                go.transform.position -= Vector3.right * go.GetComponent<SpriteRenderer>().bounds.size.x * 2;
            }

            else if (scrollSpeed < 0 && Camera.main.WorldToViewportPoint(go.transform.position).x - (bounds / 2) < 0)
            {
                go.transform.position -= Vector3.right * go.GetComponent<SpriteRenderer>().bounds.size.x * 2;
            }
        }
    }
}
