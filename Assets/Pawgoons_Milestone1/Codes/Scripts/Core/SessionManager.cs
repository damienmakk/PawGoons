using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pawgoons.Core
{
    public enum CareTask { Feed, Pet, Play }
    public enum SessionState { Menu, Playing, Complete }

    public class SessionManager : MonoBehaviour
    {
        public static SessionManager Instance { get; private set; }

        [Tooltip("Pause after the last task so the player sees the feedback before the end screen.")]
        [SerializeField] float finishDelay = 1.5f;

        public SessionState State { get; private set; } = SessionState.Menu;
        public int CompletedCount => _done.Count;
        public int TotalTasks => PetBalance.SessionTaskCount;

        public event Action StateChanged;
        public event Action ProgressChanged;
        public event Action SessionCompleted;

        readonly HashSet<CareTask> _done = new HashSet<CareTask>();
        bool _finishing;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool IsDone(CareTask task) => _done.Contains(task);

        public void StartSession()
        {
            _done.Clear();
            _finishing = false;
            SetState(SessionState.Playing);
            ProgressChanged?.Invoke();
        }

        public bool CompleteTask(CareTask task)
        {
            if (State != SessionState.Playing || _finishing) return false;
            if (!_done.Add(task)) return false;

            ProgressChanged?.Invoke();

            if (_done.Count >= TotalTasks)
            {
                _finishing = true;
                StartCoroutine(FinishRoutine());
            }
            return true;
        }

        public void ReturnToMenu()
        {
            _done.Clear();
            _finishing = false;
            if (GameManager.Instance != null) GameManager.Instance.Stats.ApplyRestBetweenSessions();
            SetState(SessionState.Menu);
            ProgressChanged?.Invoke();
        }

        IEnumerator FinishRoutine()
        {
            yield return new WaitForSeconds(finishDelay);
            if (GameManager.Instance != null) GameManager.Instance.Stats.AddXp(PetBalance.SessionBonusXp);
            _finishing = false;
            SetState(SessionState.Complete);
            SessionCompleted?.Invoke();
        }

        void SetState(SessionState next)
        {
            State = next;
            StateChanged?.Invoke();
        }
    }
}
