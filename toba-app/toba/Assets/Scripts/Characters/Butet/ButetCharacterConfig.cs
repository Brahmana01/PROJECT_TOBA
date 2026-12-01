using UnityEngine;

[CreateAssetMenu(
    fileName = "Butet_3D_RuntimeConfig",
    menuName = "TOBA/Characters/Butet Runtime Config"
)]
public sealed class ButetCharacterConfig : ScriptableObject
{
    [SerializeField]
    private GameObject prefab;

    [SerializeField]
    private GameObject thinkingPrefab;

    public GameObject Prefab => prefab;

    public GameObject ThinkingPrefab => thinkingPrefab;
}
