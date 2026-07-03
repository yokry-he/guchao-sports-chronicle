using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GuchaoSportsChronicle.UI
{
    /// <summary>
    /// 第一版主菜单入口。真实产品后续会接入存档、角色换装和运动选择。
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string trainingSceneName = "BasketballTraining";
        [SerializeField] private Button startTrainingButton;

        private void Awake()
        {
            if (startTrainingButton != null)
            {
                startTrainingButton.onClick.AddListener(LoadTrainingScene);
            }
        }

        public void LoadTrainingScene()
        {
            SceneManager.LoadScene(trainingSceneName);
        }
    }
}
