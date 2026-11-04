using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnZero
{
    // Carries only copied lobby settings; scene-owned sessions and listeners never persist.
    public static class LocalSceneFlow
    {
        private static BattleConfiguration configuration;
        private static LocalMatchSetup setup;
        private static AsyncOperation loading;

        public static bool IsLoading => loading != null && !loading.isDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            configuration = null;
            setup = null;
            loading = null;
        }

        public static LocalMatchSetup GetSetup(BattleConfiguration defaults)
        {
            return configuration == defaults && setup != null
                ? setup.Copy()
                : new LocalMatchSetup { Mode = defaults.DefaultMode };
        }

        public static bool StartMatch(BattleConfiguration source, LocalMatchSetup selection, out string error)
        {
            if (!selection.Validate(source.CreateRules(), source.Fields.Length, out error))
            {
                return false;
            }

            if (!CanLoad(GameDefinitions.LocalBattleScenePath, out error))
            {
                return false;
            }

            configuration = source;
            setup = selection.Copy();
            loading = SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath, LoadSceneMode.Single);
            return true;
        }

        public static bool ReturnToLobby(out string error)
        {
            if (!CanLoad(GameDefinitions.LocalLobbyScenePath, out error))
            {
                return false;
            }

            loading = SceneManager.LoadSceneAsync(GameDefinitions.LocalLobbyScenePath, LoadSceneMode.Single);
            return true;
        }

        private static bool CanLoad(string path, out string error)
        {
            error = null;

            if (IsLoading)
            {
                error = "A scene is already loading.";
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                error = $"Add {path} to the build scene list.";
                return false;
            }

            return true;
        }
    }
}
