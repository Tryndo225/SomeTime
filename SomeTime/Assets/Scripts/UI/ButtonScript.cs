using UnityEngine;

public class ButtonScript : MonoBehaviour
{
    [SerializeField] private ActionType actionType;
    [SerializeField] private SceneAssetHelper sceneToLoad;

    private enum ActionType
    {
        ChangeScene
    }

    public void OnButtonClick()
    {
        Debug.Log("Button clicked!");
        if (actionType == ActionType.ChangeScene)
        {
            SceneChange(sceneToLoad);
        }
    }

    public void SceneChange(SceneAssetHelper scene)
    {
        SceneManagement.Instance.ChangeScene(scene);
    }
}