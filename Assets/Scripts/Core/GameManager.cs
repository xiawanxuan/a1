using UnityEngine;

namespace MarsBase.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("游戏设置")]
        [SerializeField] private float dayLengthInSeconds = 120f;
        [SerializeField] private int startingSol = 1;
        [SerializeField] private bool isPaused = false;

        public int CurrentSol { get; private set; }
        public float DayProgress { get; private set; }
        public bool IsPaused => isPaused;

        public System.Action<int> OnSolChanged;
        public System.Action<float> OnDayProgressUpdated;
        public System.Action<bool> OnPauseStateChanged;

        private float dayTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            CurrentSol = startingSol;
        }

        private void OnDestroy()
        {
            OnSolChanged = null;
            OnDayProgressUpdated = null;
            OnPauseStateChanged = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (isPaused) return;
            UpdateDayCycle();
        }

        private void UpdateDayCycle()
        {
            dayTimer += Time.deltaTime;
            DayProgress = dayTimer / dayLengthInSeconds;
            OnDayProgressUpdated?.Invoke(DayProgress);

            if (dayTimer >= dayLengthInSeconds)
            {
                dayTimer = 0f;
                CurrentSol++;
                OnSolChanged?.Invoke(CurrentSol);
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            OnPauseStateChanged?.Invoke(isPaused);
        }

        public void SetPause(bool paused)
        {
            isPaused = paused;
            OnPauseStateChanged?.Invoke(isPaused);
        }

        public void SetDayLength(float seconds)
        {
            dayLengthInSeconds = Mathf.Max(10f, seconds);
        }
    }
}
