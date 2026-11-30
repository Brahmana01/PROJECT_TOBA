using UnityEngine;

[CreateAssetMenu(
    fileName = "Ucok_3D_RuntimeConfig",
    menuName = "TOBA/Characters/Ucok Runtime Config"
)]
public sealed class UcokCharacterConfig : ScriptableObject
{
    [SerializeField]
    private GameObject prefab;

    public GameObject Prefab => prefab;
}
