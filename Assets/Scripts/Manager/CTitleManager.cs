using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Audio;

public class CTitleManager : MonoBehaviour
{
    [Serializable]
    private class SlotView
    {
        public Button openButton;
        public Button deleteButton;
        public TMP_Text description;
        public TMP_Text progress;
        public RectTransform gauge;
    }

    [Header("메인 메뉴")]
    [SerializeField] private CanvasGroup _titleMenu;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingButton;
    [SerializeField] private Button _quitButton;

    [Header("타이틀 연출")]
    [SerializeField] private CTitleScreenView _view;

    [Header("세이브 창")]
    [SerializeField] private CanvasGroup _saveCanvas;
    [SerializeField] private Button _saveBack;
    [SerializeField] private SlotView[] _saveSlots = new SlotView[3];
    [SerializeField] private EBossClear _progressBosses =
        EBossClear.Pigritia | EBossClear.Luxuria | EBossClear.Superbia;

    [Header("사운드 설정")]
    [SerializeField] private GameObject _settingCanvas;
    [SerializeField] private Button _settingBack;
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _seSlider;
    [SerializeField] private TMP_Text _bgmValue;
    [SerializeField] private TMP_Text _seValue;

    [Header("확인창")]
    [SerializeField] private GameObject _confirmCanvas;
    [SerializeField] private TMP_Text _confirmMessage;
    [SerializeField] private Button _confirmYes;
    [SerializeField] private Button _confirmNo;

    private const string BgmVolumeKey = "Espoir.Settings.BgmVolume";
    private const string SeVolumeKey = "Espoir.Settings.SeVolume";
    private static readonly Color _SLOT_PROGRESS_COLOR = new Color(1f, 240f / 255f, 220f / 255f, 0.62f);
    private static readonly Color _SLOT_EMPTY_COLOR = new Color(1f, 240f / 255f, 220f / 255f, 0.42f);
    private static readonly Color _SLOT_ERROR_COLOR = new Color(1f, 158f / 255f, 168f / 255f, 1f);

    private CSceneFlowManager _sceneManager;
    private Action _confirmAction;
    private Button _returnFocus;
    private bool _isStarting;
    private CSoundManager _soundManager;

    void Start()
    {
        CStatusSO.Build(false);
        CItemSO.Build(false);
        CSetSO.Build(false);
        _soundManager = CSoundManager.Instance;
        _sceneManager = CSceneFlowManager.Instance;
        _titleMenu.gameObject.SetActive(true);
        SetTitleMenu(true);
        _soundManager.PlayBGM(EBackgroundSound.BaseBGM);

        _saveCanvas.gameObject.SetActive(false);
        _settingCanvas.SetActive(false);
        _confirmCanvas.SetActive(false);

        _startButton.onClick.AddListener(CallGameStart);
        _saveBack.onClick.AddListener(CallGotoTitle);
        _quitButton.onClick.AddListener(CallGameExit);
        _settingButton.onClick.AddListener(CallGameSetting);
        _settingBack.onClick.AddListener(CallGameSettingBack);

        _confirmYes.onClick.AddListener(() =>
        {
            Action action = _confirmAction;
            HideQuestion();
            action?.Invoke();
        });
        _confirmNo.onClick.AddListener( () =>
        {
            _soundManager.PlaySE(EEffectSound.Beep);
            HideQuestion();
        });

        if (_saveSlots == null || _saveSlots.Length != CSaveManager.MaxSaveSlot)
        {
            CLogger.Error("세이브 슬롯 수 안맞음");
            enabled = false;
            return;
        }

        for (int i = 0; i < _saveSlots.Length; i++)
        {

            if (_saveSlots[i] == null ||
                _saveSlots[i].openButton == null ||
                _saveSlots[i].deleteButton == null ||
                _saveSlots[i].description == null)
            {
                CLogger.Error($"{i + 1}번 세이브 슬롯 인스펙터 확인");
                enabled = false;
                return;
            }
            // 클로져를 위해서 따로 담아두기
            int slot = i;

            _saveSlots[i].openButton.onClick.AddListener(() =>
            {
                _returnFocus = _saveSlots[slot].openButton;
                CSaveManager.RefreshData(slot);
                RefreshSaveslot(slot);

                bool availableData = CSaveManager.Available(slot);

                string message = availableData
                    ? $"{slot + 1}번 슬롯에서 게임을 이어가시겠습니까?"
                    : $"{slot + 1}번 슬롯에서 새 게임을 시작하시겠습니까?";

                ShowQuestion(message, () => CallGameScene(slot, availableData));
            });

            _saveSlots[i].deleteButton.onClick.AddListener(() =>
            {
                _returnFocus = _saveSlots[slot].deleteButton;
                ShowQuestion(
                    $"{slot + 1}번 슬롯을 삭제하시겠습니까?",
                    () => CallSlotDelete(slot));
            });
        }


        _bgmSlider.SetValueWithoutNotify(Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumeKey, 1f)));
        _seSlider.SetValueWithoutNotify(Mathf.Clamp01(PlayerPrefs.GetFloat(SeVolumeKey, 1f)));
        _bgmSlider.onValueChanged.AddListener(_ => ApplyVolume());
        _seSlider.onValueChanged.AddListener(_ => ApplyVolume());
        ApplyVolume();

        RefreshRecentSlot();
        if (_view != null)
        {
            SetTitleMenu(false);
            _view.BeginGate(() =>
            {
                SetTitleMenu(true);
                _startButton.Select();
            });
        }
        else
        {
            _startButton.Select();
        }
    }

    void Update()
    {
        if (_isStarting || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (_view != null && _view.IsGate) return;

        if (_confirmCanvas.activeSelf)
            HideQuestion();
        else if (_settingCanvas.activeSelf)
            CallGameSettingBack();
        else if (_saveCanvas.gameObject.activeSelf)
            CallGotoTitle();
    }

    private void RefreshSaveslot()
    {
        for (int i = 0; i < _saveSlots.Length; i++)
        {
            RefreshSaveslot(i);
        }
    }

    private void RefreshSaveslot(int slot)
    {
        SlotView view = _saveSlots[slot];
        bool hasFile = CSaveManager.Available(slot);
        view.deleteButton.gameObject.SetActive(hasFile);
        if (view.progress != null) view.progress.gameObject.SetActive(true);

        if (hasFile && CSaveManager.GetData(slot, out CSaveData data))
        {
            view.openButton.interactable = true;
            string region = GetRegionName(data.CurrentStage);
            string progress = GetBossProgress(data.BossClear, out float ratio);
            if (CSaveManager.HasMigrationSaveWarning(slot)) progress = "저장 파일 업데이트 실패 · 플레이 가능";

            view.description.color = Color.white;
            view.description.gameObject.SetActive(true);
            view.description.text = view.progress == null ? $"{region}\n<size=75%>{progress}</size>" : region;
            if (view.progress != null)
            {
                view.progress.text = progress;
                view.progress.color = _SLOT_PROGRESS_COLOR;
            }
            if (view.gauge != null)
            {
                view.gauge.parent.gameObject.SetActive(true);
                view.gauge.anchorMax = new Vector2(ratio, 1f);
            }
            return;
        }

        string description = "빈 슬롯";
        if (hasFile)
        {
            switch (CSaveManager.SaveErrorCode[slot])
            {
                case -12:
                    description = "파일 읽기 실패";
                    break;
                case -13:
                    description = "파일 접근 실패";
                    break;
                case -14:
                    description = "파일 형식 오류";
                    break;
                case 1:
                    description = "빈 파일";
                    break;
                case 2:
                    description = "버전 오류";
                    break;
                case 3:
                    description = "스테이지 오류";
                    break;
                case 4:
                    description = "아이템 데이터 오류";
                    break;
                case 5:
                    description = "장비 데이터 오류";
                    break;
                case 6:
                    description = "퀵슬롯 데이터 오류";
                    break;
                case 7:
                    description = "퀘스트 데이터 오류";
                    break;
                default:
                    description = $"알 수 없는 오류 - {CSaveManager.SaveErrorCode[slot]}";
                    break;
            }
        }

        view.openButton.interactable = !hasFile;
        view.description.gameObject.SetActive(view.progress == null);
        if (view.gauge != null) view.gauge.parent.gameObject.SetActive(false);
        TMP_Text label = view.progress != null ? view.progress : view.description;
        label.text = view.progress != null ? $"<size=108%>{description}</size>" : description;
        label.color = hasFile ? _SLOT_ERROR_COLOR : _SLOT_EMPTY_COLOR;
    }

    private static string GetRegionName(int stage)
    {
        ESceneId? scene = GetStageScene(stage);
        return scene.HasValue ? CSceneFlowManager.GetPlaceName(scene.Value) : $"스테이지 {stage}";
    }

    private static ESceneId? GetStageScene(int stage)
    {
        return stage switch
        {
            0 => ESceneId.PradonaCamp,
            1 => ESceneId.Desert,
            2 => ESceneId.Garden,
            3 => ESceneId.Tower,
            _ => null
        };
    }

    private string GetBossProgress(EBossClear cleared, out float ratio)
    {
        int count = CGameManager.GetCompleteNumber(cleared & _progressBosses);
        int total = CGameManager.GetCompleteNumber(_progressBosses);
        ratio = total > 0 ? (float)count / total : 0f;
        return $"진척도 {count} / {total}";
    }

    private void RefreshRecentSlot()
    {
        if (_view == null) return;

        int slot = CSaveManager.RecentSlot;
        if (slot >= 0) CSaveManager.RefreshData(slot);
        if (slot < 0 || !CSaveManager.Available(slot) || !CSaveManager.GetData(slot, out CSaveData data))
        {
            _view.SetRecent(false, "", "", "", 0f);
            return;
        }

        string progress = GetBossProgress(data.BossClear, out float ratio);
        _view.SetRecent(true, $"슬롯 {slot + 1:00}", GetRegionName(data.CurrentStage), progress, ratio);
    }

    private void ApplyVolume()
    {
        float bgm = _bgmSlider.value;
        float se = _seSlider.value;

        _bgmValue.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
        _seValue.text = $"{Mathf.RoundToInt(se * 100f)}%";

        _soundManager?.SetTitleVolume(bgm, se);
    }

    private void SetTitleMenu(bool visible)
    {
        if (_view != null) _view.ShowMenu(visible);
        else _titleMenu.alpha = visible ? 1f : 0f;
        _titleMenu.interactable = visible;
        _titleMenu.blocksRaycasts = visible;
    }

    private void CallGameExit()
    {
        _returnFocus = _quitButton;
        ShowQuestion
            (
                "게임을 종료하시겠습니까?",
                () =>
                {
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                #else
                    Application.Quit();
                #endif
                }
            );
    }

    private void CallGameStart()
    {
        _soundManager?.PlaySE(EEffectSound.QuestionAppear);

        CSaveManager.RefreshAllData();
        RefreshSaveslot();

        SetTitleMenu(false);
        _saveCanvas.gameObject.SetActive(true);

        for (int i = 0; i < _saveSlots.Length; i++)
        {
            if (!_saveSlots[i].openButton.IsActive()) continue;
            if (!_saveSlots[i].openButton.IsInteractable()) continue;
            _saveSlots[i].openButton.Select();
            return;
        }
        _saveBack.Select();
    }

    private void CallGameScene(int slot, bool useSaveData)
    {
        _soundManager?.PlaySE(EEffectSound.QuestionAppear);
        if (_isStarting) return;

        CSaveManager.RefreshData(slot);
        if (CSaveManager.Available(slot) != useSaveData)
        {
            RefreshSaveslot(slot);
            ShowQuestion("슬롯의 저장 상태가 바뀌었습니다. 다시 선택해 주세요.", null);
            return;
        }

        ESceneId? destination = ESceneId.PradonaCamp;
        if (useSaveData)
        {
            if (!CSaveManager.GetData(slot, out CSaveData data))
            {
                RefreshSaveslot(slot);
                ShowQuestion("저장 데이터를 읽을 수 없습니다.", null);
                return;
            }

            destination = GetStageScene(data.CurrentStage);
        }

        if (!destination.HasValue || _sceneManager == null ||
            !_sceneManager.TryGetSceneName(destination.Value, out string sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            ShowQuestion("이 슬롯의 시작 씬을 열 수 없습니다.", null);
            return;
        }

        int previousSlot = _sceneManager.TargetSaveData;
        bool previousLoad = _sceneManager.LoadSavedData;

        _sceneManager.TargetSaveData = slot;
        _sceneManager.LoadSavedData = useSaveData;
        _isStarting = true;
        _sceneManager.FirstLoadFromTitle = true;

        if (!_sceneManager.Travel(destination.Value))
        {
            _sceneManager.TargetSaveData = previousSlot;
            _sceneManager.LoadSavedData = previousLoad;
            _isStarting = false;
            ShowQuestion("씬 이동을 시작할 수 없습니다.", null);
            return;
        }

        if (useSaveData) CSaveManager.SetRecentSlot(slot);
        _saveCanvas.interactable = false;
        _saveCanvas.blocksRaycasts = false;
    }

    private void CallGotoTitle()
    {
        _soundManager?.PlaySE(EEffectSound.QuestionAppear);
        _saveCanvas.gameObject.SetActive(false);
        SetTitleMenu(true);
        _startButton.Select();
    }

    private void CallGameSetting()
    {
        SetTitleMenu(false);
        _settingCanvas.SetActive(true);
        _bgmSlider.Select();
    }

    private void CallGameSettingBack()
    {
        PlayerPrefs.SetFloat(BgmVolumeKey, _bgmSlider.value);
        PlayerPrefs.SetFloat(SeVolumeKey, _seSlider.value);
        PlayerPrefs.Save();

        _settingCanvas.SetActive(false);
        SetTitleMenu(true);
        _settingButton.Select();
    }

    private void ShowQuestion(string shownText, Action action)
    {
        _soundManager?.PlaySE(EEffectSound.QuestionAppear);
        SetTitleMenu(false);
        _saveCanvas.interactable = false;
        _saveCanvas.blocksRaycasts = false;
        _confirmMessage.text = shownText;
        _confirmAction = action;
        _confirmYes.gameObject.SetActive(action != null);
        _confirmCanvas.SetActive(true);
        _confirmNo.Select();
    }

    private void HideQuestion()
    {
        _confirmCanvas.SetActive(false);
        _confirmAction = null;
        _confirmMessage.text = "";
        SetTitleMenu(!_saveCanvas.gameObject.activeSelf);
        _saveCanvas.interactable = true;
        _saveCanvas.blocksRaycasts = true;
        if (_returnFocus != null && _returnFocus.IsInteractable())
            _returnFocus.Select();
        else
            _saveBack.Select();
    }

    private void CallSlotDelete(int slot)
    {
        if (CSaveManager.DeleteData(slot))
        {
            RefreshSaveslot(slot);
            RefreshRecentSlot();
            _saveSlots[slot].openButton.Select();
        }
        else
        {
            CLogger.Error($"{slot} : 저장 데이터 삭제에 실패했습니다.");
            ShowQuestion("저장 데이터를 삭제하지 못했습니다.", null);
        }
    }
}
