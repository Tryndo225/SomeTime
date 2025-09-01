using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class DoorInteract : MonoBehaviour
{
    [SerializeField] private GameObject player;

    [SerializeField] private Vector3 movePosition;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        if (player.GetComponent<Inventory>().obtainedObjects.Any())
        {
            player.GetComponent<Inventory>().obtainedObjects.Last().gameObject.SetActive(false);
            player.GetComponent<Inventory>().obtainedObjects.RemoveAt(player.GetComponent<Inventory>().obtainedObjects.Count - 1);

            StartCoroutine(FadeControlCoroutine());
        }
    }
    private IEnumerator FadeControlCoroutine()
    {
        yield return StartCoroutine(FadeCoroutine(1));

        player.transform.position = movePosition;

        StartCoroutine(FadeCoroutine(0));

    }
    private IEnumerator FadeCoroutine(float value)
    {
        while (true)
        {
            if (Mathf.Abs(value - GameObject.Find("Fader").GetComponent<Image>().color.a) < 0.1)
            {
                GameObject.Find("Fader").GetComponent<Image>().color = new Color(0, 0, 0, value);
                break;
            }

            GameObject.Find("Fader").GetComponent<Image>().color += new Color(0, 0, 0, value > GameObject.Find("Fader").GetComponent<Image>().color.a ? Time.deltaTime * 2 : Time.deltaTime * -2);
            yield return null;
        }
    }
}
