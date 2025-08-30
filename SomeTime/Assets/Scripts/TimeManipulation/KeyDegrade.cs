using UnityEngine;

public class KeyDegrade : MonoBehaviour, ITimeAffectable
{
    [SerializeField] private float goneTime;
    [SerializeField] private GameObject player;
    [SerializeField] private Vector3 defaultPosition;

    private bool pickedUp = false;

    private void Start()
    {
        defaultPosition = gameObject.transform.position;
    }

    public float GetMaxTime() => goneTime;

    public void UpdateObject(float currentTime, bool m)
    {
        gameObject.GetComponent<SpriteRenderer>().color = new Color(0, 0, 0, 1 - (currentTime / goneTime));
        if (currentTime / goneTime >= 1)
        {
            gameObject.GetComponent<Collider2D>().enabled = false;

            if (!pickedUp) return;

            pickedUp = false;
            player.GetComponent<Inventory>().ItemDrop(gameObject);
            gameObject.transform.position = defaultPosition;
        }
        else if (!pickedUp)
        {
            gameObject.GetComponent<Collider2D>().enabled = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        gameObject.GetComponent<Collider2D>().enabled = false;
        pickedUp = true;
        player.GetComponent<Inventory>().ItemPickup(gameObject);
    }
}