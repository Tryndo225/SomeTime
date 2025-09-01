using UnityEngine;
using System.Collections;
using System.Linq;
using UnityEngine.UI;

public class Fading : MonoBehaviour
{
    [SerializeField] private bool goToScene = false;
    [SerializeField, ShowIf(nameof(goToScene))] private SceneAssetHelper sceneToGoTo;

    public void Fade(GameObject player = null, Vector3? moveTo = null)
    {
        StartCoroutine(FadeControlCoroutine(player, moveTo));
    }

    private IEnumerator FadeControlCoroutine(GameObject player = null, Vector3? moveTo = null)
    {
        yield return StartCoroutine(FadeCoroutine(1));

        if (player is not null && moveTo is not null)
            player.transform.position = (Vector3)moveTo;
        else if (goToScene && player is not null && moveTo is null)
        {
            SceneManagement.Instance.ChangeScene(sceneToGoTo);
            StopAllCoroutines();
            yield break;
        }

        StartCoroutine(FadeCoroutine(0));
    }

    private IEnumerator FadeCoroutine(float value)
    {
        while (true)
        {
            if (Mathf.Abs(value - gameObject.GetComponent<Image>().color.a) < 0.1)
            {
                GameObject.Find("Fader").GetComponent<Image>().color = new Color(0, 0, 0, value);
                break;
            }

            GameObject.Find("Fader").GetComponent<Image>().color += new Color(0, 0, 0, value > gameObject.GetComponent<Image>().color.a ? Time.deltaTime * 2 : Time.deltaTime * -2);
            yield return null;
        }
    }
}