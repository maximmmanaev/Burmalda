using Burmalda.Movement;
using Burmalda.DebugVisuals.HudDesign;
using Burmalda.Core;
using Burmalda.Camp;
using Burmalda.Currencies;
using Burmalda.FateRoll;
using Burmalda.RunLifecycle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// Экран Броска Судьбы (PRD v10 §16, §31): два кубика, три сектора шансов с
    /// процентами (смерть / Алтарь / на месте), что на кону, кнопки «Бросить» и
    /// «Отказаться». Показывается по <see cref="RunState.FateRollOffered"/>; после
    /// вращения обеих костей удерживает результат. Ввод и симуляция стоят до закрытия.
    /// </summary>
    public sealed class FateRollOverlay : MonoBehaviour
    {
        private const float ResultHoldSeconds = 1.6f;
        private const float RollDuration = .96f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var host = new GameObject(nameof(FateRollOverlay));
            host.AddComponent<FateRollOverlay>();
            DontDestroyOnLoad(host);
        }

        private RunController _runController;
        private CurrencyController _currency;
        private CampController _camp;
        private RunState _wired;
        private GameObject _panel;
        private Text _title, _stake, _result, _deathLabel, _altarLabel, _inPlaceLabel;
        private Transform _leftDie, _rightDie;
        private GameObject _unknown, _diceView;
        private FateRollResult _roll;
        private float _elapsed;
        private bool _rolling;
        private AudioSource _audio;
        private AudioClip _click;
        private Button _rollButton, _declineButton;

        internal bool ShowingResultFor(RunState run) =>
            ReferenceEquals(run, _wired) && _rolling && _panel != null && _panel.activeInHierarchy;

        private void Start()
        {
            EnsureEventSystemExists();
            BuildPanel();
        }

        private void Update()
        {
            if (_runController == null) _runController = FindFirstObjectByType<RunController>();
            if (_currency == null) _currency = FindFirstObjectByType<CurrencyController>();
            if (_camp == null) _camp = FindFirstObjectByType<CampController>();
            SyncRunState(_runController != null ? _runController.RunState : null);

            if (!_rolling || !GameplayGate.CanEnter) return;
            float last = _elapsed;
            _elapsed += Time.unscaledDeltaTime;
            const float lead = .14f;
            float duration = RollDuration - lead;
            if (last < RollDuration)
            {
                EmberDie.Pose(_leftDie, _roll.Die1, -1, Mathf.Clamp01(_elapsed / duration));
                EmberDie.Pose(_rightDie, _roll.Die2, 1, Mathf.Clamp01((_elapsed - lead) / duration));
                if (last < duration * .62f && _elapsed >= duration * .62f)
                    ExpeditionAudio.Play(ExpeditionAudio.Step, _audio, _click, .8f);
                if (_elapsed >= RollDuration)
                {
                    ExpeditionAudio.Play(ExpeditionAudio.Step, _audio, _click);
                    _result.text = FateRollOutcomeText.BuildMessage(_roll).Replace(" — ", "\n");
                    _result.color = Color.Lerp(FateRollOutcomeText.ResolveColor(_roll.Outcome), Color.white, .34f);
                }
            }
            if (_elapsed >= RollDuration + ResultHoldSeconds) Close();
        }

        private void Close()
        {
            _rolling = false;
            if (_panel != null) _panel.SetActive(false);
            GameplayGate.SetFate(false);
        }

        private void OnDisable()
        {
            Close();
            SyncRunState(null);
        }

        private void SyncRunState(RunState current)
        {
            if (ReferenceEquals(current, _wired)) return;
            if (_wired != null)
            {
                Close();
                _wired.FateRollOffered -= HandleOffered;
                _wired.FateRolled -= HandleRolled;
                _wired.Died -= HandleDied;
            }

            _wired = current;
            if (_wired == null) return;
            _wired.FateRollOffered += HandleOffered;
            _wired.FateRolled += HandleRolled;
            _wired.Died += HandleDied;
        }

        private void HandleOffered(int rollIndex)
        {
            if (_panel == null) return;
            var chances = FateRollRules.Chances(rollIndex, _wired.FateModifier);
            _title.text = FateRollScreenText.Title(rollIndex);
            _deathLabel.text = SectorText(FateRollScreenText.Death(chances));
            _altarLabel.text = SectorText(FateRollScreenText.Altar(chances));
            _inPlaceLabel.text = SectorText(FateRollScreenText.InPlace(chances));
            GameplayGate.SetFate(true);
            var mana = _currency != null && _currency.RunManaCrystals != null ? _currency.RunManaCrystals.Total : 0;
            _stake.text = FateRollScreenText.Stake(mana, _camp != null ? _camp.Carried.Count : 0);
            _result.text = "";
            _rollButton.gameObject.SetActive(true);
            _declineButton.gameObject.SetActive(true);
            _rolling = false;
            _unknown.SetActive(true);
            _diceView.SetActive(false);
            _panel.SetActive(true);
        }

        private void HandleRolled(FateRollResult result)
        {
            if (_panel == null) return;
            _roll = result;
            _rolling = true;
            _elapsed = 0;
            _rollButton.gameObject.SetActive(false);
            _declineButton.gameObject.SetActive(false);
            _unknown.SetActive(false);
            _diceView.SetActive(true);
            EmberDie.Pose(_leftDie, result.Die1, -1, 0);
            EmberDie.Pose(_rightDie, result.Die2, 1, 0);
        }

        private void HandleDied(string reason)
        {
            if (!_rolling) Close();
        }

        private void HandleRollClicked()
        {
            if (!_rolling && GameplayGate.CanEnter) _wired?.RollFate();
        }

        private void HandleDeclineClicked()
        {
            if (!_rolling && GameplayGate.CanEnter) _wired?.DeclineFate();
        }

        private static void EnsureEventSystemExists()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var host = new GameObject(nameof(EventSystem));
            DontDestroyOnLoad(host);
            host.AddComponent<EventSystem>();
            host.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildPanel()
        {
            var canvasHost = new GameObject(nameof(FateRollOverlay) + "_Canvas");
            canvasHost.transform.SetParent(transform, worldPositionStays: false);
            var canvas = canvasHost.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 108;
            var scaler = canvasHost.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000, 1260);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasHost.AddComponent<GraphicRaycaster>();
            _audio = gameObject.AddComponent<AudioSource>();
            _click = StepClickController.BuildClickClip();

            var shade = HudUiPrimitives.CreateRect(canvasHost.transform, "Shade");
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Image>().color = new Color(0.04f,.01f,.08f,.73f);
            _panel = shade.gameObject;
            var panel = HudUiPrimitives.EmberPanel(shade, "FateRollPanel");
            panel.rectTransform.sizeDelta = new Vector2(940, 1110);
            _title = NewText("Title", 62, new Vector2(0, 456), 880, 90);
            _title.color = new Color32(255, 212, 130, 255);
            _stake = NewText("Stake", 37, new Vector2(0, 368), 880, 70);
            var view = HudUiPrimitives.CreateRect(shade, "Dice");
            _diceView = view.gameObject;
            view.sizeDelta = new Vector2(816, 408);
            view.anchoredPosition = new Vector2(0, 145);
            var stage = ModelStage.Create(view, 768, 384, 1.24f, 0);
            _leftDie = stage.Add("Die", Vector3.zero);
            _rightDie = stage.Add("Die", Vector3.zero);
            _unknown = HudUiPrimitives.CreateRect(shade, "Unrolled").gameObject;
            foreach (int side in new[] { -1, 1 })
            {
                var die = HudUiPrimitives.EmberPanel(_unknown.transform, "Die", true);
                die.rectTransform.sizeDelta = new Vector2(168,168);
                die.rectTransform.anchoredPosition = new Vector2(side*144, 121);
                die.rectTransform.localRotation = Quaternion.Euler(0, 0, side*-8);
                var mark = HudUiPrimitives.CreateLabel(die.transform, "Unknown", "?", 108,
                    new Color32(83, 39, 20, 255), true, TextAnchor.MiddleCenter);
                mark.rectTransform.sizeDelta = die.rectTransform.sizeDelta;
            }
            _deathLabel = Sector(-288, new Color32(255, 131, 118, 255));
            _altarLabel = Sector(0, new Color32(255, 203, 107, 255));
            _inPlaceLabel = Sector(288, new Color32(120, 241, 202, 255));
            _result = NewText("Result", 50, new Vector2(0, -359), 843, 275);
            _result.resizeTextForBestFit = true;
            _result.resizeTextMaxSize = 50;
            _rollButton = NewButton(GameText.Choose("Roll", "Бросить"), new Vector2(-216, -425), HandleRollClicked);
            _declineButton = NewButton(GameText.Choose("Decline", "Отказаться"), new Vector2(216, -425), HandleDeclineClicked);
            _panel.SetActive(false);
        }

        private Text Sector(float x, Color32 color)
        {
            var plaque = HudUiPrimitives.CreateRoundedPanel(_panel.transform, "Chance",
                new Color32(46, 28, 33, 255), color, 2, 14);
            plaque.rectTransform.sizeDelta = new Vector2(270, 143);
            plaque.rectTransform.anchoredPosition = new Vector2(x, -112);
            var label = NewText("Percent", 32, new Vector2(x, -112), 265, 137);
            label.color = color;
            return label;
        }

        private static string SectorText(string label)
        {
            int split = label.LastIndexOf(' ');
            return label.Substring(0, split) + "\n<size=58>" + label.Substring(split+1) + "</size>";
        }

        private Text NewText(string name, int size, Vector2 pos, float width, float height)
        {
            var rect = HudUiPrimitives.CreateRect(_panel.transform, name);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = pos;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        private Button NewButton(string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var image = HudDesign.HudUiPrimitives.EmberPanel(_panel.transform, label + "Button", pos.x < 0);
            var rect = image.rectTransform;
            rect.sizeDelta = new Vector2(398, 136);
            rect.anchoredPosition = pos;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            var textRect = HudUiPrimitives.CreateRect(rect, "Label");
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var text = textRect.gameObject.AddComponent<Text>();
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 38;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            if (pos.x < 0) text.color = new Color32(58, 28, 12, 255);
            return button;
        }
    }
}
