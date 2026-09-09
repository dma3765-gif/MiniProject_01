using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UITitleMenuManager : MonoBehaviour
{
    private AudioManager _audioManager;

#if UNITY_EDITOR
    private void OnValidate()
    {
        AudioManager audioManager = GetComponent<AudioManager>();
        if (audioManager == null)
        {
            audioManager = gameObject.AddComponent<AudioManager>();
        }
        audioManager.ApplyDefaultClipsInEditor();
    }
#endif

    private void Awake()
    {
        _audioManager = GetComponent<AudioManager>();
        if (_audioManager == null)
        {
            _audioManager = gameObject.AddComponent<AudioManager>();
        }
    }

    private void Start()
    {
        _audioManager.PlayMenuMusic();
    }

    public void ClickStart()
    {
        _audioManager.PlayMenuSelection();
        SceneManager.LoadScene("Game");
    }

    public void ClickExit()
    {
        _audioManager.PlayMenuSelection();
        Application.Quit();
    }
}
