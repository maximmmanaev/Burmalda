using Burmalda.Core;
using Burmalda.Movement;
using Burmalda.DebugVisuals.HudDesign;
using System;
using System.Collections.Generic;
using System.Linq;
using Burmalda.Artifacts;
using Burmalda.Camp;
using UnityEngine;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// Лагерь (§22). Постаменты отражают сохранённый прогресс, сборку и уровень предмета.
    /// </summary>
    public sealed class CampScreen : MonoBehaviour
    {
        private static CampScreen _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var host = new GameObject(nameof(CampScreen));
            _instance = host.AddComponent<CampScreen>();
            DontDestroyOnLoad(host);
        }

        /// <summary>Открывает экран Лагеря. <paramref name="onStartRun"/> — «Новая экспедиция».</summary>
        public static void Open(CampController camp, Action onStartRun)
        {
            if (_instance != null) _instance.Show(camp, onStartRun);
        }

        private sealed class Column
        {
            public CollectibleKind Kind;
            public Transform Figure;
            public Text Name, Level;
            public Button Upgrade, Prev, Next;
            public Text UpgradeLabel;
        }

        private CampController _campController;
        private Action _onStartRun;
        private GameObject _panel;
        private Text _coins;
        private readonly Dictionary<CollectibleKind, Column> _columns = new Dictionary<CollectibleKind, Column>();

        private Camp.Camp Camp => _campController.Camp;

        private RectTransform _courtyard;
        private ModelStage _stage;
        private AudioSource _audio;
        private float _openedAt;
        private RawImage _firelight;
        private readonly RectTransform[] _sparks = new RectTransform[12];

        private void Start()
        {
            BuildPanel();
            GameplayGate.SetCamp(true);
        }

        private void Update()
        {
            if (_panel == null || !_panel.activeSelf) return;
            // Fit the painted vista and 3D geometry together. Keep the two outer plinths in frame.
            float scale = Mathf.Min(1.27f, ((RectTransform)_panel.transform).rect.height / 1920f);
            _courtyard.localScale = Vector3.one * scale;
            float age = Time.unscaledTime - _openedAt;
            float sweep = Mathf.Exp(-age * 3);
            _firelight.color = new Color(1,.53f,.07f,.42f+.08f*Mathf.Sin(age*9)+.05f*Mathf.Sin(age*17));
            for (int i = 0; i < _sparks.Length; i++)
            {
                float t = Mathf.Repeat(age * (.65f + i*.027f) + i*.38197f, 1);
                _sparks[i].anchoredPosition = new Vector2(63*Mathf.Sin(i*7f+t*3) + t*40, -295 + 318*t);
                _sparks[i].localScale = Vector3.one * Mathf.Sin(Mathf.PI*t);
            }
            foreach (var column in _columns.Values)
            {
                float side = column.Kind == CollectibleKind.Idol ? -1 : 1;
                column.Figure.localRotation = Quaternion.Euler(0, side * (13 + sweep*45)
                    + 5 * Mathf.Sin(age*1.35f), 0);
            }
        }

        private void Chime() => ExpeditionAudio.Play(ExpeditionAudio.Beat, _audio, ProceduralSfx.Beat(0));

        private void Show(CampController camp, Action onStartRun)
        {
            _campController = camp;
            _onStartRun = onStartRun;
            if (_panel == null) BuildPanel();
            GameplayGate.SetCamp(true);
            _openedAt = Time.unscaledTime;
            Camp.Progress.AutoEquipIfEmpty();
            Refresh();
            _panel.SetActive(true);
        }

        private void Refresh()
        {
            _coins.text = GameText.Choose("Coins: ", "Монеты: ") + CoinsOf();
            foreach (var column in _columns.Values)
            {
                var state = CampPedestals.For(Camp.Progress, column.Kind);
                var activeId = column.Kind == CollectibleKind.Idol ? Camp.Progress.ActiveIdolId : Camp.Progress.ActiveTotemId;
                var item = activeId != null ? CollectibleCatalog.Get(activeId) : null;
                var level = item != null ? Camp.Progress.LevelOf(item.Id) : 0;
                var shown = item ?? state.Item;
                int total = shown?.PartsRequired ?? 0;
                int lit = item != null ? total : state.Lit;
                var props = new MaterialPropertyBlock();
                props.SetFloat("_Lit", total == 0 ? 0 : (float)lit / total);
                props.SetFloat("_Level", level);
                props.SetFloat("_Pity", state.PityGlow);
                column.Figure.GetComponent<MeshRenderer>().SetPropertyBlock(props);
                column.Figure.localScale = Vector3.one * (.94f + level * .08f);
                column.Name.text = shown?.Name ?? (column.Kind == CollectibleKind.Idol
                    ? GameText.Choose("Idol", "Идол") : GameText.Choose("Totem", "Тотем"));
                column.Level.text = item != null ? $"L{level}" : total > 0 ? $"{lit}/{total}" : "";
                column.Name.rectTransform.anchoredPosition = new Vector2(0, total == 0 ? 0 : 20);
                var assembled = Assembled(column.Kind);
                column.Prev.gameObject.SetActive(assembled.Count > 1);
                column.Next.gameObject.SetActive(assembled.Count > 1);

                var canUpgrade = item != null && level < CollectionProgress.MaxLevel;
                column.Upgrade.gameObject.SetActive(canUpgrade);
                if (canUpgrade)
                {
                    var price = CampUpgrades.PriceFor(item, level);
                    column.UpgradeLabel.text = $"L{level + 1}  ·  {price}";
                    column.Upgrade.interactable = CoinsOf() >= price;
                }
            }
        }

        private int CoinsOf() => _campController.Coins;

        private List<CollectibleItem> Assembled(CollectibleKind kind) =>
            CollectibleCatalog.All.Where(i => i.Kind == kind && Camp.Progress.IsAssembled(i)).ToList();

        private void Cycle(CollectibleKind kind, int step)
        {
            var list = Assembled(kind);
            if (list.Count == 0) return;
            var current = kind == CollectibleKind.Idol ? Camp.Progress.ActiveIdolId : Camp.Progress.ActiveTotemId;
            var index = Mathf.Max(0, list.FindIndex(i => i.Id == current));
            Camp.Equip(list[(index + step + list.Count) % list.Count].Id);
            Refresh();
        }

        private void Upgrade(CollectibleKind kind)
        {
            var id = kind == CollectibleKind.Idol ? Camp.Progress.ActiveIdolId : Camp.Progress.ActiveTotemId;
            if (id != null && Camp.TryUpgrade(id))
            {
                _openedAt = Time.unscaledTime;
                Chime();
            }
            Refresh();
        }

        private void StartRun()
        {
            if (!GameplayGate.CanEnter || !_panel.activeSelf) return;
            Chime();
            _panel.SetActive(false);
            GameplayGate.SetCamp(false);
            _onStartRun?.Invoke();
        }

        private void BuildPanel()
        {
            if (_panel != null) return;
            var canvasHost = new GameObject(nameof(CampScreen) + "_Canvas");
            canvasHost.transform.SetParent(transform, false);
            var canvas = canvasHost.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 112;
            var scaler = canvasHost.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasHost.AddComponent<GraphicRaycaster>();

            _panel = Rect("CampPanel", canvasHost.transform, Vector2.zero, Vector2.zero).gameObject;
            var rect = (RectTransform)_panel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _panel.AddComponent<Image>().color = new Color32(16, 10, 25, 255);
            _audio = gameObject.AddComponent<AudioSource>();
            var art = _courtyard = Rect("Sanctuary", rect, new Vector2(1080,1920), Vector2.zero);
            art.gameObject.AddComponent<RawImage>().texture = Resources.Load<Texture2D>("Ember/Camp");
            var glow = CampArtPainter.GlowTexture();
            foreach (float x in new[] { -302f, 0f, 302f })
            {
                var shade = Rect("Contact shadow", art, new Vector2(355,118),
                    new Vector2(x, x == 0 ? -389 : -228)).gameObject.AddComponent<RawImage>();
                shade.texture = glow;
                shade.color = new Color(.06f,.018f,.062f,.91f);
                shade.raycastTarget = false;
            }
            _firelight = Rect("Firelight", art, new Vector2(438,436), new Vector2(0,-242))
                .gameObject.AddComponent<RawImage>();
            _firelight.texture = glow;
            _firelight.raycastTarget = false;
            var view = Rect("Courtyard", art, art.sizeDelta, Vector2.zero);
            _stage = ModelStage.Create(view, 720, 1280, 80f/9f, 18);
            var arch = _stage.Add("Gateway", new Vector3(0, .04f, 0));
            arch.localScale = new Vector3(1.05f,1.21f,1);
            _stage.Add("Brazier", new Vector3(0, -.68f, -9.7f));
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = Rect("Spark", art, new Vector2(5,11), Vector2.zero);
                var light = spark.gameObject.AddComponent<Image>();
                light.color = new Color32(255,230,121,255);
                light.raycastTarget = false;
                spark.localRotation = Quaternion.Euler(0,0,i*47f);
                _sparks[i] = spark;
            }
            var portal = Rect("Enter", art, new Vector2(356,435), new Vector2(0,248));
            portal.gameObject.AddComponent<Image>().color = Color.clear;
            portal.gameObject.AddComponent<Button>().onClick.AddListener(StartRun);

            var header = HudUiPrimitives.EmberPanel(rect, "Balance");
            header.rectTransform.sizeDelta = new Vector2(485, 102);
            header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(.5f,1);
            header.rectTransform.anchoredPosition = new Vector2(0,-110);
            _coins = Label(header.transform, "", 44, Vector2.zero, 458, 85, new Color32(255,215,132,255));
            BuildColumn(CollectibleKind.Idol, -302);
            BuildColumn(CollectibleKind.Totem, 302);
            var start = Button(rect, GameText.Choose("New expedition", "Новая экспедиция"),
                Vector2.zero, new Vector2(694,158), StartRun, true);
            var play = (RectTransform)start.transform;
            play.anchorMin = play.anchorMax = new Vector2(.5f,.14f);
#if BURMALDA_CRAZYGAMES_BASIC
            var sound = (RectTransform)Button(rect, "Test sound", Vector2.zero, new Vector2(350,98), Chime).transform;
            sound.anchorMin = sound.anchorMax = new Vector2(.5f,.046f);
#endif
            _panel.SetActive(false);
        }

        private void BuildColumn(CollectibleKind kind, float x)
        {
            var column = new Column { Kind = kind };
            var basePos = new Vector3(x/108, -.74f, -4.25f);
            _stage.Add("Plinth", basePos);
            column.Figure = _stage.Add(kind.ToString(), basePos + Vector3.up * 1.37f);
            var plaque = HudUiPrimitives.EmberPanel(_panel.transform, kind.ToString());
            plaque.rectTransform.sizeDelta = new Vector2(432, 134);
            plaque.rectTransform.anchoredPosition = new Vector2(x, -392);
            column.Name = Label(plaque.transform, "", 42, new Vector2(0,18), 240, 56, Color.white);
            column.Level = Label(plaque.transform, "", 33, new Vector2(0,-33), 200, 46, new Color32(255,213,122,255));
            column.Prev = Button(plaque.transform, "‹", new Vector2(-166, 0), new Vector2(98,126), () => Cycle(kind, -1));
            column.Next = Button(plaque.transform, "›", new Vector2(166, 0), new Vector2(98,126), () => Cycle(kind, 1));
            column.Upgrade = Button(_panel.transform, "", new Vector2(x, -538), new Vector2(394, 122), () => Upgrade(kind), true);
            column.UpgradeLabel = column.Upgrade.GetComponentInChildren<Text>();
            _columns[kind] = column;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            return r;
        }

        private static Text Label(Transform parent, string text, int size, Vector2 pos, float width, float height, Color color)
        {
            var t = Rect("Text", parent, new Vector2(width, height), pos).gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        private static Button Button(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, bool primary = false)
        {
            var image = HudUiPrimitives.EmberPanel(parent, "Button", primary);
            var r = image.rectTransform;
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            var button = r.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            Label(r, label, primary ? 54 : 42, Vector2.zero, size.x - 26, size.y,
                primary ? new Color32(66,30,17,255) : Color.white);
            return button;
        }
    }
}
