using System.Collections;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The deck menu: one <see cref="TileCountView"/> per different tile in the <see cref="PlayerDeck"/>, with how many
    /// copies there are, sorted by colour then name. The top bar's Deck button toggles it. Kept up to date while open.
    /// Also shows the deck size, which, like <see cref="CoinsView"/>, follows playback: tiles added through
    /// <see cref="ShowAdded"/> fly to the deck icon and count up as each lands.
    /// </summary>
    public class DeckScreen : Singleton<DeckScreen>
    {
        [Tooltip("The panel shown and hidden, e.g. DeckMenu (with a MenuPanel to slide). Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Parent for the tiles, e.g. DeckMenu › panel › LayoutRoot (with a grid layout).")]
        [SerializeField] private Transform layoutRoot;

        [Tooltip("The TileView prefab (with a TileCountView).")]
        [SerializeField] private TileCountView itemPrefab;

        [Tooltip("Opens the menu, or closes it when open, e.g. the top bar's Deck button.")]
        [SerializeField] private Button toggleButton;

        [Tooltip("Optional. Closes the menu. Give it a MenuPanel (Is Menu off, with a Show Delay) to slide it in after the panel.")]
        [SerializeField] private Button closeButton;

        [Tooltip("Optional. Shows how many tiles are in the deck, e.g. the Deck button's text.")]
        [SerializeField] private TMP_Text deckCountText;

        [Tooltip("Format for the deck count; {0} is the number.")]
        [SerializeField] private string deckCountFormat = "{0}";

        [Header("Flying Tiles")]
        [Tooltip("Where added tiles fly to, e.g. the deck icon. Defaults to the toggle button, else this object.")]
        [SerializeField] private Transform flyTarget;

        [Tooltip("Projectile flown to the deck for each added tile, tinted with the tile's shape colour if the style says so. Without it the count goes up at once.")]
        [SerializeField] private ProjectileStyleSO tileProjectile;

        [Tooltip("Palette the projectile tint comes from. Use the board's palette.")]
        [SerializeField] private PaletteSO palette;

        [Tooltip("An addition is split over up to this many projectiles.")]
        [Min(1)]
        [SerializeField] private int maxProjectilesPerAdd = 10;

        [Tooltip("Seconds between the projectiles of one addition.")]
        [Min(0f)]
        [SerializeField] private float launchInterval = 0.06f;

        [Tooltip("Optional. Pops as each tile lands. Defaults to the fly target.")]
        [SerializeField] private Transform pulseTarget;

        [Min(1f)]
        [SerializeField] private float pulseScale = 1.25f;

        [Min(0f)]
        [SerializeField] private float pulseDuration = 0.15f;

        [Tooltip("Optional. Played each time tiles are added to the count.")]
        [SerializeField] private SoundProfileSO collectSound;

        private readonly List<TileCountView> items = new List<TileCountView>();
        private readonly List<TileDataSO> order = new List<TileDataSO>();
        private readonly Dictionary<TileDataSO, int> counts = new Dictionary<TileDataSO, int>();
        private Deck subscribedDeck;

        // The number on screen: the deck size minus tiles still in flight.
        private int shownCount;
        private Transform pulseTransform;
        private Vector3 pulseRestScale;
        private Coroutine pulseRoutine;
        private MenuPanel closeSlide;

        /// <summary>True while the menu is shown or sliding in.</summary>
        public bool IsOpen => MenuPanel.GetShown(panel);

        /// <summary>Where added tiles fly to.</summary>
        public Transform FlyTarget => flyTarget != null ? flyTarget : toggleButton != null ? toggleButton.transform : transform;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            pulseTransform = pulseTarget != null ? pulseTarget : FlyTarget;
            pulseRestScale = pulseTransform.localScale;

            if (panel == null || layoutRoot == null || itemPrefab == null)
            {
                Debug.LogError($"{name}: DeckScreen needs Panel, Layout Root and Item Prefab assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the DeckScreen object itself, or the menu can't reopen.", this);
            }

            if (closeButton != null) closeButton.TryGetComponent(out closeSlide);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (toggleButton != null) toggleButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            TrySubscribe();
        }

        private void Start()
        {
            // PlayerDeck may wake after this object's OnEnable.
            TrySubscribe();
        }

        private void OnDisable()
        {
            if (toggleButton != null) toggleButton.onClick.RemoveListener(Toggle);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (subscribedDeck != null)
            {
                subscribedDeck.Changed -= OnDeckChanged;
                subscribedDeck.Removed -= OnTilesRemoved;
            }
            subscribedDeck = null;
            // A pulse cut short must not leave the icon enlarged.
            if (pulseTransform != null) pulseTransform.localScale = pulseRestScale;
            pulseRoutine = null;
        }

        protected override void OnDestroy()
        {
            ClearItems();
            base.OnDestroy();
        }

        /// <summary>
        /// Shows <paramref name="count"/> copies of <paramref name="data"/> already added to the deck: flies them from
        /// world position <paramref name="origin"/> to <see cref="FlyTarget"/>, and the count goes up as each lands.
        /// Every addition to the deck needs this, or the count falls behind.
        /// </summary>
        public void ShowAdded(TileDataSO data, int count, Vector3 origin)
        {
            if (count <= 0) return;

            if (tileProjectile == null || tileProjectile.Prefab == null || !isActiveAndEnabled)
            {
                AddShown(count);
                return;
            }

            Color colour = data != null ? data.GetShapeColor(palette) : Color.white;
            StartCoroutine(LaunchTiles(count, origin, colour));
        }

        private IEnumerator LaunchTiles(int count, Vector3 origin, Color colour)
        {
            int projectiles = Mathf.Min(count, maxProjectilesPerAdd);
            WaitForSeconds wait = launchInterval > 0f ? new WaitForSeconds(launchInterval) : null;

            for (int i = 0; i < projectiles; i++)
            {
                // Spread the count evenly; the first few carry the remainder.
                int share = count / projectiles + (i < count % projectiles ? 1 : 0);
                Launch(share, origin, colour);
                if (wait != null && i < projectiles - 1) yield return wait;
            }
        }

        private void Launch(int share, Vector3 origin, Color colour)
        {
            DamageProjectile projectile = tileProjectile.Spawn(origin);
            // Kept in the UI scene, which stays loaded, so tiles picked as the fight unloads still arrive.
            SceneManager.MoveGameObjectToScene(projectile.gameObject, gameObject.scene);
            projectile.Launch(tileProjectile, origin, FlyTarget, colour, () =>
            {
                if (this == null) return;
                AddShown(share);
            });
        }

        private void AddShown(int count)
        {
            shownCount += count;
            RefreshCount();
            Pulse();
            PlayCollectSound();
        }

        private void PlayCollectSound()
        {
            if (collectSound == null || !collectSound.HasClips) return;

            SFXManager sfx = SFXManager.instance;
            if (sfx != null) sfx.PlaySound(collectSound);
        }

        private void Pulse()
        {
            if (pulseDuration <= 0f || pulseTransform == null || !isActiveAndEnabled) return;

            if (pulseRoutine != null) StopCoroutine(pulseRoutine);
            pulseRoutine = StartCoroutine(PulseRoutine());
        }

        private IEnumerator PulseRoutine()
        {
            float elapsed = 0f;
            while (elapsed < pulseDuration)
            {
                // Jumps to full size, then eases back.
                float t = elapsed / pulseDuration;
                pulseTransform.localScale = pulseRestScale * Mathf.Lerp(pulseScale, 1f, t * (2f - t));
                yield return null;
                elapsed += Time.deltaTime;
            }
            pulseTransform.localScale = pulseRestScale;
            pulseRoutine = null;
        }

        public void Open()
        {
            Rebuild();
            // Reset first, so the button slides in again after its delay even if it was left active. Skipped while
            // open, where Open only brings the menu to the top.
            bool wasOpen = IsOpen;
            if (closeSlide != null && !wasOpen) closeSlide.HideImmediate();
            MenuPanel.SetShown(panel, true);
            if (closeSlide != null) closeSlide.Show();
        }

        public void Close()
        {
            if (closeSlide != null) closeSlide.Hide();
            MenuPanel.SetShown(panel, false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        private void TrySubscribe()
        {
            if (subscribedDeck != null) return;
            Deck deck = CurrentDeck();
            if (deck == null) return;

            subscribedDeck = deck;
            subscribedDeck.Changed += OnDeckChanged;
            subscribedDeck.Removed += OnTilesRemoved;
            shownCount = deck.Count;
            RefreshCount();
        }

        private static Deck CurrentDeck()
        {
            return PlayerDeck.instance != null ? PlayerDeck.instance.Deck : null;
        }

        private void OnDeckChanged()
        {
            // The count is shown by whoever added the tiles (ShowAdded), when they land.
            if (IsOpen) Rebuild();
        }

        private void OnTilesRemoved(int count)
        {
            // Removals have nothing to wait for, like coins spent.
            shownCount = Mathf.Max(0, shownCount - count);
            RefreshCount();
        }

        private void RefreshCount()
        {
            if (deckCountText == null || subscribedDeck == null) return;
            deckCountText.text = string.Format(deckCountFormat, shownCount);
        }

        private void Rebuild()
        {
            ClearItems();
            if (itemPrefab == null || layoutRoot == null) return;

            Deck deck = CurrentDeck();
            if (deck == null)
            {
                Debug.LogWarning($"{name}: no PlayerDeck found, so the deck menu is empty.", this);
                return;
            }

            order.Clear();
            counts.Clear();
            foreach (TileDataSO data in deck.Tiles)
            {
                if (data == null) continue;
                if (counts.TryGetValue(data, out int count))
                {
                    counts[data] = count + 1;
                    continue;
                }
                counts.Add(data, 1);
                order.Add(data);
            }
            order.Sort(CompareTiles);

            foreach (TileDataSO data in order)
            {
                TileCountView item = Instantiate(itemPrefab, layoutRoot);
                item.Show(data, counts[data]);
                items.Add(item);
            }
        }

        /// <summary>By colour (in <see cref="TileColourUtils.All"/> order, colourless last), then by name.</summary>
        public static int CompareTiles(TileDataSO a, TileDataSO b)
        {
            int byColour = ColourOrder(a.Colour).CompareTo(ColourOrder(b.Colour));
            if (byColour != 0) return byColour;
            return string.CompareOrdinal(a.DisplayName, b.DisplayName);
        }

        private static int ColourOrder(TileColour colour)
        {
            for (int i = 0; i < TileColourUtils.All.Count; i++)
            {
                if (TileColourUtils.All[i] == colour) return i;
            }
            return TileColourUtils.All.Count;
        }

        private void ClearItems()
        {
            foreach (TileCountView item in items)
            {
                if (item == null) continue;
                // Deactivated first so the grid lays out without it this frame; Destroy happens at the end of it.
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            items.Clear();
        }
    }
}
