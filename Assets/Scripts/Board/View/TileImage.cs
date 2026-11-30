using System.Collections.Generic;
using benjohnson;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// UI version of <see cref="TileView"/>: draws a <see cref="TileDataSO"/> inside a RectTransform with UI Images,
    /// for menus such as the tile choice screen. Builds its own child layers, stretched to fill this rect: the outline
    /// (the shape drawn with the GGO2026/UI Tile Outline shader), the shape on top of it (a <see cref="Mask"/>, so the
    /// pattern is clipped to it), the pattern inside it, and the icon. A tile with a custom sprite is drawn as that one
    /// sprite, untinted, outlined unless the tile turns that off. Hovering the tile shows its tooltip, with base numbers.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TileImage : MonoBehaviour, ITooltipSource
    {
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineThicknessId = Shader.PropertyToID("_OutlineThickness");

        // One outline material per shader and palette, shared by every TileImage so they can batch.
        private static readonly Dictionary<(Shader, PaletteSO), Material> OutlineMaterials = new Dictionary<(Shader, PaletteSO), Material>();

        [Tooltip("Palette the layer tints and the outline come from. Use the same one as the board (BoardViewSettings › Tile Palette).")]
        [SerializeField] private PaletteSO palette;

        [Tooltip("The GGO2026/UI Tile Outline shader. Without it (or a palette) tiles are drawn without an outline.")]
        [SerializeField] private Shader outlineShader;

        [Tooltip("Show the tile's tooltip on hover (its shape takes the pointer; clicks still reach a button holding it). " +
                 "Turn off for tiles that are only decoration, such as ones flying to the deck.")]
        [SerializeField] private bool showTooltip = true;

        private Image outline;
        private Image shape;
        private Mask shapeMask;
        private Image pattern;
        private Image icon;

        public TileDataSO Data { get; private set; }

        /// <summary>Draws <paramref name="data"/>, or nothing when it is null.</summary>
        public void Show(TileDataSO data)
        {
            Data = data;
            BuildLayers();

            if (data == null)
            {
                SetLayer(outline, null, Color.white);
                SetLayer(shape, null, Color.white);
                SetLayer(pattern, null, Color.white);
                SetLayer(icon, null, Color.white);
                return;
            }

            if (data.HasCustomSprite)
            {
                SetOutline(data.CustomSpriteOutline ? data.CustomSprite : null);
                SetLayer(shape, data.CustomSprite, Color.white);
                SetLayer(pattern, null, Color.white);
                SetLayer(icon, null, Color.white);
                shapeMask.enabled = false;
                return;
            }

            if (palette == null) Debug.LogWarning($"{name}: TileImage has no Palette, so tiles are drawn white.", this);

            SetOutline(data.Shape);
            SetLayer(shape, data.Shape, data.GetShapeColor(palette));
            SetLayer(pattern, data.Shape != null ? data.Pattern : null, data.GetPatternColor(palette));
            SetLayer(icon, data.Icon, data.GetIconColor(palette));
            shapeMask.enabled = pattern.gameObject.activeSelf;
        }

        /// <summary>
        /// The drawn tile's tooltip. Base numbers: a tile in a menu isn't about to fire, and menus are also shown
        /// outside fights.
        /// </summary>
        public void BuildTooltip(TooltipContent content)
        {
            if (Data == null) return;
            new TileTooltipSource(Data, null).BuildTooltip(content);
        }

        private void BuildLayers()
        {
            if (shape != null) return;

            // The outline is its own layer behind the shape rather than drawn by the shape itself, because the shape
            // is the pattern's mask and the mask would otherwise let the pattern spill into the outline.
            outline = CreateLayer("Outline", transform);
            shape = CreateLayer("Shape", transform);
            if (showTooltip)
            {
                // The shape is the hover area. Pointer events bubble up, so a button holding the tile still gets clicks.
                shape.raycastTarget = true;
                if (!TryGetComponent(out TooltipTrigger _)) gameObject.AddComponent<TooltipTrigger>();
            }
            shapeMask = shape.gameObject.AddComponent<Mask>();
            shapeMask.showMaskGraphic = true;
            pattern = CreateLayer("Pattern", shape.transform);
            icon = CreateLayer("Icon", transform);

            // Behind any children already there, such as a count badge.
            outline.transform.SetSiblingIndex(0);
            shape.transform.SetSiblingIndex(1);
            icon.transform.SetSiblingIndex(2);
        }

        /// <summary>Shows the outline around <paramref name="sprite"/>, or hides it (no sprite, shader or palette).</summary>
        private void SetOutline(Sprite sprite)
        {
            Material material = GetOutlineMaterial();
            if (material == null) sprite = null;

            outline.material = material;
            SetLayer(outline, sprite, Color.white);
        }

        private Material GetOutlineMaterial()
        {
            if (outlineShader == null || palette == null) return null;

            if (!OutlineMaterials.TryGetValue((outlineShader, palette), out Material material) || material == null)
            {
                material = new Material(outlineShader) { name = $"UI Tile Outline ({palette.name})" };
                OutlineMaterials[(outlineShader, palette)] = material;
            }

            // Set every time so palette edits in Play mode show on the next tile drawn.
            material.SetColor(OutlineColorId, palette.OutlineColor);
            material.SetFloat(OutlineThicknessId, palette.OutlineThickness);
            return material;
        }

        private static Image CreateLayer(string layerName, Transform parent)
        {
            GameObject go = new GameObject(layerName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = go.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false; // Only the shape takes the pointer, for the tooltip (see BuildLayers).
            return image;
        }

        private static void SetLayer(Image layer, Sprite sprite, Color colour)
        {
            layer.sprite = sprite;
            layer.color = colour;
            layer.gameObject.SetActive(sprite != null);
        }
    }
}
