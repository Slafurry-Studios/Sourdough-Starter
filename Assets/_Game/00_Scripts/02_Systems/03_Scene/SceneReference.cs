using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// A scene *name* stored in an asset instead of a hardcoded string, so a
/// renamed scene file is a single asset edit and every caller (menu buttons,
/// triggers, bootstrap) follows along.
///
/// Naming rule enforced by OnValidate: two-digit prefix, underscore, then a
/// PascalCase name - `00_Boot`, `01_MainMenuScene`, `02_GameplayScene`.
/// </summary>
[CreateAssetMenu(fileName = "SceneRef_Scene", menuName = "Game/Scene Reference")]
public class SceneReference : ScriptableObject
{
    private static readonly Regex NamingRule = new(@"^\d{2}_[A-Za-z][A-Za-z0-9]*$");

    [Tooltip("Scene name exactly as it appears in Build Settings, e.g. 01_MainMenuScene.")]
    [SerializeField] private string sceneName;

    public string SceneName => sceneName;

    public bool IsAssigned => !string.IsNullOrWhiteSpace(sceneName);

    public static bool IsValidSceneName(string name)
        => !string.IsNullOrEmpty(name) && NamingRule.IsMatch(name);

    public override string ToString() => string.IsNullOrEmpty(sceneName) ? name : sceneName;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!IsAssigned || IsValidSceneName(sceneName))
            return;

        Debug.LogWarning(
            $"[SceneReference] '{name}' has scene name '{sceneName}', which breaks the XX_YYYYScene rule " +
            "(00_Boot, 01_MainMenuScene, 02_GameplayScene).",
            this);
    }
#endif
}
