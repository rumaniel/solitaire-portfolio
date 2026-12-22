using UnityEngine;

namespace Data.Table
{
    /// <summary>Table backdrop definition: background sprite, optional material and tint. Loaded via Addressables.</summary>
    [CreateAssetMenu(fileName = "TableTheme", menuName = "Solitaire/Table/Theme")]
    public class TableThemeAsset : ScriptableObject
    {
        [SerializeField] private Sprite background;
        [Tooltip("Null renders with the default UI material.")]
        [SerializeField] private Material material;
        [SerializeField] private Color tint = Color.white;

        public Sprite Background => background;
        public Material Material => material;
        public Color Tint => tint;
    }
}
