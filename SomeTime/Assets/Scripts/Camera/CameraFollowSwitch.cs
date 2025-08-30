using Unity.VisualScripting;
using UnityEngine;

public class CameraFollowSwitch : MonoBehaviour
{
    [SerializeField, ReadOnly] private Transform player;
    [SerializeField] private Vector2 boundsXY;

    private void OnValidate()
    {
        boundsXY = new Vector2(Mathf.Max(0, boundsXY.x), Mathf.Max(0, boundsXY.y));
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    private void LateUpdate()
    {
        if (player != null)
        {
            var difference = player.position - transform.position;

            if (difference.x > boundsXY.x)
            {
                transform.position = new Vector3(transform.position.x + 2 * boundsXY.x, transform.position.y, transform.position.z);
            }
            else if (difference.x < -boundsXY.x)
            {
                transform.position = new Vector3(transform.position.x - 2 * boundsXY.x, transform.position.y, transform.position.z);
            }

            if (difference.y > boundsXY.y)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y + 2 * boundsXY.y, transform.position.z);
            }
            else if (difference.y < -boundsXY.y)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y - 2 * boundsXY.y, transform.position.z);
            }
        }
    }
}