using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class DoorInteract : MonoBehaviour
{
    [SerializeField] private GameObject player;

    [SerializeField] private Vector3 movePosition;
    [SerializeField] private bool exit = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        if (player.GetComponent<Inventory>().obtainedObjects.Any())
        {
            player.GetComponent<Inventory>().obtainedObjects.Last().gameObject.SetActive(false);
            player.GetComponent<Inventory>().obtainedObjects.RemoveAt(player.GetComponent<Inventory>().obtainedObjects.Count - 1);

            if (exit)
                GameObject.Find("Fader").GetComponent<Fading>().Fade(player, null);
            else
                GameObject.Find("Fader").GetComponent<Fading>().Fade(player, movePosition);
        }
    }
}