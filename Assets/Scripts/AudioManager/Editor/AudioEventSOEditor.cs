using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using AudioMP;

[CustomEditor(typeof(AudioEventSO))]
public class AudioEventSOEditor : Editor
{
    private AudioSource _previewSource;

    private SerializedProperty _audioClips;
    private SerializedProperty _randomizeVolume;
    private SerializedProperty _volumen;
    private SerializedProperty _minVolume;
    private SerializedProperty _maxVolume;
    private SerializedProperty _randomizePitch;
    private SerializedProperty _pitch;
    private SerializedProperty _minPitch;
    private SerializedProperty _maxPitch;
    private SerializedProperty _mixerGroup;

    // Binds serialized properties and creates a hidden AudioSource for previewing
    private void OnEnable()
    {
        _audioClips = serializedObject.FindProperty("audioClips");
        _randomizeVolume = serializedObject.FindProperty("randomizeVolume");
        _volumen = serializedObject.FindProperty("volumen");
        _minVolume = serializedObject.FindProperty("minVolume");
        _maxVolume = serializedObject.FindProperty("maxVolume");
        _randomizePitch = serializedObject.FindProperty("randomizePitch");
        _pitch = serializedObject.FindProperty("pitch");
        _minPitch = serializedObject.FindProperty("minPitch");
        _maxPitch = serializedObject.FindProperty("maxPitch");
        _mixerGroup = serializedObject.FindProperty("mixerGroup");

        GameObject previewObj = GameObject.Find("AudioPreview_Hidden");
        if (previewObj == null)
        {
            previewObj = new GameObject("AudioPreview_Hidden");
            previewObj.hideFlags = HideFlags.HideAndDontSave;
            previewObj.AddComponent<AudioSource>();
        }

        _previewSource = previewObj.GetComponent<AudioSource>();
    }

    private void OnDisable()
    {
        if (_previewSource != null)
            DestroyImmediate(_previewSource.gameObject);
    }

    // Draws custom inspector with conditional volume/pitch fields and null-clip validation
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(_audioClips, true);
        DrawNullClipsWarning();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Volume Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(_randomizeVolume);

        if (_randomizeVolume.boolValue)
        {
            EditorGUILayout.PropertyField(_minVolume);
            EditorGUILayout.PropertyField(_maxVolume);
        }
        else
        {
            EditorGUILayout.PropertyField(_volumen);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Pitch Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(_randomizePitch);

        if (_randomizePitch.boolValue)
        {
            EditorGUILayout.PropertyField(_minPitch);
            EditorGUILayout.PropertyField(_maxPitch);
        }
        else
        {
            EditorGUILayout.PropertyField(_pitch);
        }

        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(_mixerGroup);

        serializedObject.ApplyModifiedProperties();

        AudioEventSO audioEvent = (AudioEventSO)target;

        GUILayout.Space(15);
        GUILayout.Label("Preview Controls", EditorStyles.boldLabel);
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("▶ Play Preview", GUILayout.Height(30)))
        {
            if (_previewSource != null && audioEvent != null && audioEvent.SetupSource(_previewSource) > 0f)
                _previewSource.Play();
            else
                EditorWindow.focusedWindow?.ShowNotification(new GUIContent("Selected AudioClip is null or empty"));
        }

        if (GUILayout.Button("■ Stop", GUILayout.Height(30)))
        {
            if (_previewSource != null && _previewSource.isPlaying)
                _previewSource.Stop();
        }

        GUILayout.EndHorizontal();
    }

    // Checks for empty slots anywhere inside the audioClips array
    private void DrawNullClipsWarning()
    {
        if (_audioClips.arraySize == 0)
        {
            EditorGUILayout.HelpBox("No AudioClips assigned.", MessageType.Warning);
            return;
        }

        List<int> nullIndices = new List<int>();
        for (int i = 0; i < _audioClips.arraySize; i++)
        {
            if (_audioClips.GetArrayElementAtIndex(i).objectReferenceValue == null)
                nullIndices.Add(i);
        }

        if (nullIndices.Count > 0)
        {
            string indicesText = string.Join(", ", nullIndices);
            EditorGUILayout.HelpBox($"Missing AudioClip(s) at element index: {indicesText}.", MessageType.Warning);
        }
    }
}
