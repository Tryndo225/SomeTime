using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct ParalaxScale
{
    public Transform Background;
    public float Smoothing;

    public ParalaxScale(Transform background, float smoothing)
    {
        Background = background;
        Smoothing = smoothing;
    }

    public static ParalaxScale Default => new ParalaxScale(null, 0.5f);
}

public class ParalaxEffect : MonoBehaviour
{
    [SerializeField] private List<ParalaxScale> backgrounds;
    [SerializeField, ReadOnly] private Transform player;
    [SerializeField, ReadOnly] private Transform mainCamera;

    private void OnValidate()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        mainCamera = Camera.main?.transform;
    }

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        mainCamera = Camera.main?.transform;
    }

    private void Update()
    {
        Vector3 originalPosition = mainCamera.position;
        if (player != null)
        {
            for (int i = 0; i < backgrounds.Count; i++)
            {
                var targetPosition = Vector3.Lerp(originalPosition, player.position, backgrounds[i].Smoothing);
                backgrounds[i].Background.position = new Vector3(targetPosition.x, targetPosition.y, backgrounds[i].Background.position.z);
            }
        }
    }
}