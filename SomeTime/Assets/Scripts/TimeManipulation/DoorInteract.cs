using System.Linq;
using UnityEngine;

public class DoorInteract : MonoBehaviour
{
    [SerializeField] private GameObject player;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        if (player.GetComponent<Inventory>().obtainedObjects.Any())
        {
            player.GetComponent<Inventory>().obtainedObjects.Last().gameObject.SetActive(false);
            player.GetComponent<Inventory>().obtainedObjects.RemoveAt(player.GetComponent<Inventory>().obtainedObjects.Count - 1);
            gameObject.SetActive(false);
        }
    }
}
