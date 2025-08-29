using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [SerializeField] public List<GameObject> obtainedObjects;

    [SerializeField] private float objectOffsetY;
    [SerializeField] private float objectOffsetX;
    [SerializeField] private float objectSpacing;
    void Update()
    {
        for (int i = 0; i < obtainedObjects.Count; i++)
        {
            Vector2 newPosition = Camera.main.ScreenToWorldPoint(new Vector2(objectOffsetX + (i * objectSpacing), Screen.height - objectOffsetY));

            obtainedObjects[i].transform.position = newPosition;
        }
    }
    public void ItemPickup(GameObject pickup)
    {
        obtainedObjects.Add(pickup);
    }

    public void ItemDrop(GameObject drop)
    {
        obtainedObjects.Remove(drop);
    }
}
