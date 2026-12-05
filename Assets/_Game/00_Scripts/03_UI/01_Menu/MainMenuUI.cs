using Slafurry.Systems.Scene;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slafurry.UI.Menu
{
    /// <summary>
    /// Root of the main menu. Owns which panel is open and routes the Play
    /// button through a SceneReference asset - no scene name string lives in
    /// this script, so renaming the scene file only means editing that asset.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Scene")]
        [Tooltip("Scene loaded by Play. Assign a SceneReference asset (e.g. SceneRef_02_GameplayScene).")]
        [SerializeField] private SceneReference gameplayScene;

        [Header("Panels")]
        [SerializeField] private MenuScreen aboutScreen;
        [SerializeField] private MenuScreen settingsScreen;
        [SerializeField] private MenuScreen exitPopup;

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            CloseTopMost();
        }

        /// <summary>Closes the topmost open panel. Returns false when the menu is already idle.</summary>
        public bool CloseTopMost()
        {
            if (IsOpen(exitPopup))
            {
                CloseExit();
                return true;
            }

            if (IsOpen(settingsScreen))
            {
                CloseSettings();
                return true;
            }

            if (IsOpen(aboutScreen))
            {
                CloseAbout();
                return true;
            }

            return false;
        }

        public void Play()
        {
            if (gameplayScene == null || !gameplayScene.IsAssigned)
            {
                Debug.LogWarning(
                    "[MainMenuUI] No gameplay scene assigned. Create a SceneReference asset for the " +
                    "XX_YYYYScene you want to load and assign it to MainMenuUI.gameplayScene.",
                    this);
                return;
            }

            SceneSystem.Load(gameplayScene);
        }

        public void OpenAbout()
        {
            CloseOthers(aboutScreen);
            Show(aboutScreen);
        }

        public void CloseAbout() => Hide(aboutScreen);

        public void OpenSettings()
        {
            CloseOthers(settingsScreen);
            Show(settingsScreen);
        }

        public void CloseSettings() => Hide(settingsScreen);

        public void OpenExit()
        {
            CloseOthers(exitPopup);
            Show(exitPopup);
        }

        public void CloseExit() => Hide(exitPopup);

        private void CloseOthers(MenuScreen keep)
        {
            if (aboutScreen != null && aboutScreen != keep) aboutScreen.Hide();
            if (settingsScreen != null && settingsScreen != keep) settingsScreen.Hide();
            if (exitPopup != null && exitPopup != keep) exitPopup.Hide();
        }

        private static bool IsOpen(MenuScreen screen) => screen != null && screen.IsVisible;

        private static void Show(MenuScreen screen)
        {
            if (screen != null) screen.Show();
        }

        private static void Hide(MenuScreen screen)
        {
            if (screen != null) screen.Hide();
        }
    }
}
