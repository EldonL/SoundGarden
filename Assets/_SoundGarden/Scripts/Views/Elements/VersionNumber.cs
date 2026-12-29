using UnityEngine;
using TMPro;

namespace SoundGarden.Views.Elements
{

    public class VersionNumber : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _versionNumber;
        private
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            _versionNumber.text = Application.version;
        }


    }

}