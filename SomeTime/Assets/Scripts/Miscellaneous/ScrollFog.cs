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

            if (Camera.main.WorldToViewportPoint(go.transform.position).x > 1)
            {
                go.transform.position -= Vector3.right * go.GetComponent<SpriteRenderer>().bounds.size.x * 2;
            }
        }
    }
}
