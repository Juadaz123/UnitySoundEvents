using UnityEngine;
using UnityEditor;
using AudioMP;

[CustomEditor(typeof(SFXEvent))]
public class SFXEventEditor : Editor
{
    private AudioSource _previewSource;
    private SerializedProperty _audioEventProp;
    private SerializedProperty _playOnStartProp;

    private void OnEnable()
    {
        _audioEventProp = serializedObject.FindProperty("_audioEvent");
        _playOnStartProp = serializedObject.FindProperty("_playOnStart");
        CreatePreviewSource();
    }

    private void OnDisable()
    {
        if (_previewSource != null)
            DestroyImmediate(_previewSource.gameObject);
    }

    // Creates a hidden AudioSource to preview clips without mutating scene components
    private void CreatePreviewSource()
    {
        GameObject previewObj = new GameObject("SFXEvent_Preview_Hidden")
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        _previewSource = previewObj.AddComponent<AudioSource>();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(_audioEventProp);
        EditorGUILayout.PropertyField(_playOnStartProp);

        serializedObject.ApplyModifiedProperties();

        SFXEvent sfxEvent = (SFXEvent)target;
        HandleShortcuts(sfxEvent);

        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("▶ Preview (K / Space)", GUILayout.Height(28)))
            TogglePreview(sfxEvent);

        if (GUILayout.Button("■ Stop", GUILayout.Height(28)))
            StopPreview();

        EditorGUILayout.EndHorizontal();
    }

    // Listens for K or Space key presses when not typing in a text field
    private void HandleShortcuts(SFXEvent sfxEvent)
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown && !EditorGUIUtility.editingTextField)
        {
            if (e.keyCode == KeyCode.K || e.keyCode == KeyCode.Space)
            {
                TogglePreview(sfxEvent);
                e.Use();
                Repaint();
            }
        }
    }

    private void TogglePreview(SFXEvent sfxEvent)
    {
        if (_previewSource == null || sfxEvent == null || sfxEvent.AudioEvent == null) return;

        if (_previewSource.isPlaying)
        {
            _previewSource.Stop();
        }
        else if (sfxEvent.AudioEvent.SetupSource(_previewSource) > 0f)
        {
            _previewSource.Play();
        }
    }

    private void StopPreview()
    {
        if (_previewSource != null && _previewSource.isPlaying)
            _previewSource.Stop();
    }
}
