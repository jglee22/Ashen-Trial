using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class TitleScreenController : MonoBehaviour
    {
        [SerializeField] private string gameplaySceneName;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private RecordsPanel records;
        [SerializeField] private InputActionReference cancelActionReference;
        private InputAction cancelAction;
        private bool startRequested;

        private void Awake()
        {
            if (cancelActionReference != null && cancelActionReference.action != null)
                cancelAction = cancelActionReference.action.Clone();
        }

        private void OnEnable()
        {
            if (cancelAction == null) return;
            cancelAction.performed += OnCancel;
            cancelAction.Enable();
        }

        private void OnDisable()
        {
            if (cancelAction == null) return;
            cancelAction.performed -= OnCancel;
            cancelAction.Disable();
        }

        private void OnDestroy() => cancelAction?.Dispose();
        private void OnCancel(InputAction.CallbackContext context)
        {
            if (settings != null && settings.IsOpen) settings.Close();
            else if (records != null && records.IsOpen) records.Close();
        }

        public void StartGame()
        {
            if (startRequested) return;
            if (string.IsNullOrWhiteSpace(gameplaySceneName) ||
                !Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                Debug.LogError("TitleScreenController: Build Settings에 등록된 게임 씬 이름을 설정하세요.", this);
                return;
            }

            startRequested = true;
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
