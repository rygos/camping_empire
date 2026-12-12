using CampingEmpire.Application;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.UnityAdapters
{
    public sealed class BootstrapEntry : MonoBehaviour
    {
        private void Start()
        {
            SceneManager.LoadSceneAsync(SceneCatalog.MainMenu, LoadSceneMode.Single);
        }
    }
}
