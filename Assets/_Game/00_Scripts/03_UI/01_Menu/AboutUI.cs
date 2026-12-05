using UnityEngine;
using UnityEngine.UI;

namespace Slafurry.UI.Menu
{
    /// <summary>
    /// Fills the About panel's version label from the player build info, so it
    /// never drifts from Project Settings.
    /// </summary>
    public class AboutUI : MonoBehaviour
    {
        [SerializeField] private Text versionLabel;
        [SerializeField] private string versionPrefix = "v";

        private void Start()
        {
            if (versionLabel == null) return;

            versionLabel.text = $"{Application.productName}  {versionPrefix}{Application.version}";
        }
    }
}
