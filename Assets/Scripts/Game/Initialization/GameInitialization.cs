using System.Collections;
using UI.MainMenuUi;
using UnityEngine;

public class GameInitialization : MonoBehaviour
{
    [SerializeField] private Blackout _blackout;
    
    public IEnumerator Start()
    {
        Time.timeScale = 1f;
        
        WinterMansionAudioManager.Instance?.SetMenuActive(false);
        
        yield return new WaitForEndOfFrame();
        StartCoroutine(_blackout.FadeOut());
    }
}
