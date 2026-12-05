using UnityEngine;

namespace Slafurry.UI.Menu
{
    /// <summary>
    /// Confirm-to-quit popup. Cancel just closes the panel; Confirm leaves the
    /// game (or Play Mode when running in the Editor).
    /// </summary>
    public class ExitPopupUI : MonoBehaviour
    {
        [SerializeField] private MenuScreen screen;

        public void Open()
        {
            if (screen != null) screen.Show();
        }

        public void Cancel()
        {
            if (screen != null) screen.Hide();
        }

        public void Confirm()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
