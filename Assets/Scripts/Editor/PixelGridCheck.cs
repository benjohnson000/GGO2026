using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// Finds sprites that the Pixel Perfect Camera's upscale render texture will distort: ones drawn at a size other
    /// than their art's pixel size, or whose edges fall between pixels of the low-res grid. Run it from
    /// Tools > Pixel Grid Check, in Play mode to include objects spawned at runtime (e.g. charm icons). Each warning
    /// selects its object when clicked. The grid is measured from world (0, 0), which is a pixel edge while the camera
    /// sits at (0, 0) with an even reference resolution.
    /// </summary>
    public static class PixelGridCheck
    {
        // A tenth of a pixel; floats from layout maths are never exact.
        private const float Tolerance = 0.1f;

        [MenuItem("Tools/Pixel Grid Check")]
        private static void Run()
        {
            int problems = 0;

            foreach (Image image in Resources.FindObjectsOfTypeAll<Image>())
            {
                if (!IsShownInScene(image.gameObject) || !image.enabled || image.sprite == null) continue;

                Vector3[] corners = new Vector3[4];
                image.rectTransform.GetWorldCorners(corners);
                bool checkSize = image.type == Image.Type.Simple && !image.preserveAspect;
                problems += Check(image, image.sprite, corners[0], corners[2], checkSize);
            }

            foreach (SpriteRenderer spriteRenderer in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
            {
                if (!IsShownInScene(spriteRenderer.gameObject) || !spriteRenderer.enabled || spriteRenderer.sprite == null) continue;

                Bounds bounds = spriteRenderer.bounds;
                bool checkSize = spriteRenderer.drawMode == SpriteDrawMode.Simple;
                problems += Check(spriteRenderer, spriteRenderer.sprite, bounds.min, bounds.max, checkSize);
            }

            if (problems == 0) Debug.Log("Pixel Grid Check: every shown sprite is at its pixel size and on the pixel grid.");
            else Debug.LogWarning($"Pixel Grid Check: {problems} sprite(s) will distort with an upscale render texture. See the warnings above.");
        }

        private static bool IsShownInScene(GameObject gameObject)
        {
            return gameObject.scene.IsValid() && gameObject.activeInHierarchy;
        }

        /// <summary>Warns about one sprite drawn from <paramref name="a"/> to <paramref name="b"/> in world space. Returns 1 if it has a problem.</summary>
        private static int Check(Component owner, Sprite sprite, Vector3 a, Vector3 b, bool checkSize)
        {
            float ppu = sprite.pixelsPerUnit;
            // Mirrored objects (scale -1) have their corners swapped.
            Vector2 min = Vector2.Min(a, b) * ppu;
            Vector2 max = Vector2.Max(a, b) * ppu;
            Vector2 drawn = max - min;
            Vector2 art = sprite.rect.size;

            string issue = null;
            if (Quaternion.Angle(owner.transform.rotation, Quaternion.identity) > 0.01f)
            {
                issue = "is rotated";
            }
            else if (checkSize && (Mathf.Abs(drawn.x - art.x) > Tolerance || Mathf.Abs(drawn.y - art.y) > Tolerance))
            {
                issue = $"is drawn at {drawn.x:0.##}x{drawn.y:0.##}px but its art is {art.x:0}x{art.y:0}px " +
                        $"(size it to {art.x / ppu:0.####}x{art.y / ppu:0.####} units)";
            }
            else if (!OnGrid(min.x) || !OnGrid(min.y) || !OnGrid(max.x) || !OnGrid(max.y))
            {
                issue = $"has edges between pixels (bottom-left at {min.x:0.##}, {min.y:0.##}px; " +
                        "positions and sizes should be whole multiples of 1/PPU)";
            }

            if (issue == null) return 0;

            Debug.LogWarning($"Pixel Grid Check: {GetPath(owner.transform)} ({sprite.name}) {issue}.", owner);
            return 1;
        }

        private static bool OnGrid(float pixels)
        {
            return Mathf.Abs(pixels - Mathf.Round(pixels)) <= Tolerance;
        }

        private static string GetPath(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent) path = $"{parent.name}/{path}";
            return path;
        }
    }
}
