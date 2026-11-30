using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Corner save indicator: a wax tablet being written on with a stylus. Shown for a couple of seconds after each
// run save. Frames come from Tools/Icons/save_tablet.py (Images/Misc/SaveTablet).
public class SaveIcon : MonoBehaviour
{
    public static SaveIcon Instance { get; private set; }

    [Tooltip("Animation frames, played once from the first each time the icon is shown; the last frame holds.")]
    [SerializeField] Sprite[] frames;
    [SerializeField] float framesPerSecond = 20f;
    [SerializeField] float visibleSeconds = 2f;
    [SerializeField] float fadeSeconds = 0.2f;

    Image _image;
    CanvasGroup _group;
    Coroutine _routine;

    void Awake()
    {
        Instance = this;
        CacheComponents();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void CacheComponents()
    {
        if (_image == null)
            _image = GetComponent<Image>();
        if (_group == null)
            _group = GetComponent<CanvasGroup>();
    }

    public static void Show()
    {
        if (Instance == null)
            Instance = FindObjectOfType<SaveIcon>(true);
        if (Instance != null)
            Instance.ShowInternal();
    }

    void ShowInternal()
    {
        CacheComponents();
        gameObject.SetActive(true);
        if (_routine != null)
            StopCoroutine(_routine);
        _routine = StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        float t = 0f;
        while (t < visibleSeconds)
        {
            if (frames != null && frames.Length > 0 && _image != null)
            {
                int frame = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(t * framesPerSecond));
                _image.sprite = frames[frame];
            }
            if (_group != null && fadeSeconds > 0f)
                _group.alpha = Mathf.Clamp01(Mathf.Min(t, visibleSeconds - t) / fadeSeconds);
            yield return null;
            t += Time.unscaledDeltaTime;
        }
        _routine = null;
        gameObject.SetActive(false);
    }
}
