using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using AudioMP;

public class SoundEventWindow : EditorWindow
{
    private const string PrefabsPath = "Assets/Prefabs";

    [SerializeField] private string _savePath = "Assets/Audio/Events";
    [SerializeField] private string _assetName = "NewAudioEvent";

    private SerializedObject _windowSerializedObject;
    private SerializedProperty _savePathProp;
    private SerializedProperty _assetNameProp;

    private SFXEvent[] _sceneEvents;
    private SFXEvent _selectedEvent;
    private AudioSource _previewSource;
    private Vector2 _scrollPos;
    private GUIStyle _boldButtonStyle;

    private string _statusMessage;
    private MessageType _statusType = MessageType.Info;

    [MenuItem("AudioController/Sound Events Window")]
    public static void OpenWindow()
    {
        GetWindow<SoundEventWindow>("Sound Events");
    }

    // Creates an SFXEvent GameObject from the Hierarchy / GameObject menu
    [MenuItem("GameObject/SoundEvent/SFXEvent", false, 10)]
    public static void CreateSFXEventFromMenu(MenuCommand menuCommand)
    {
        GameObject go = new GameObject("SFX_Event");
        go.AddComponent<SFXEvent>();
        GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
        Undo.RegisterCreatedObjectUndo(go, "Create SFXEvent GameObject");
        Selection.activeGameObject = go;
    }

    private void OnEnable()
    {
        _windowSerializedObject = new SerializedObject(this);
        _savePathProp = _windowSerializedObject.FindProperty("_savePath");
        _assetNameProp = _windowSerializedObject.FindProperty("_assetName");

        CreatePreviewSource();
        RefreshSceneEvents();

        Undo.undoRedoPerformed += OnUndoRedo;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;

        if (_previewSource != null)
            DestroyImmediate(_previewSource.gameObject);
    }

    private void OnHierarchyChange()
    {
        RefreshSceneEvents();
        Repaint();
    }

    private void OnUndoRedo()
    {
        RefreshSceneEvents();
        SetStatus("Undo/Redo applied.", MessageType.Info);
        Repaint();
    }

    private void CreatePreviewSource()
    {
        GameObject previewObj = new GameObject("Window_AudioPreview_Hidden")
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        _previewSource = previewObj.AddComponent<AudioSource>();
    }

    // Finds all SFXEvent components currently active in the scene
    private void RefreshSceneEvents()
    {
#if UNITY_2023_1_OR_NEWER
        _sceneEvents = FindObjectsByType<SFXEvent>(FindObjectsSortMode.None);
#else
        _sceneEvents = FindObjectsOfType<SFXEvent>();
#endif
    }

    private void SetStatus(string message, MessageType type = MessageType.Info)
    {
        _statusMessage = message;
        _statusType = type;
    }

    // Selects, pings, and smoothly frames the target GameObject in the SceneView
    private void FocusObjectInScene(GameObject target)
    {
        if (target == null) return;

        Selection.activeGameObject = target;
        EditorGUIUtility.PingObject(target);

        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            Bounds focusBounds = new Bounds(target.transform.position, Vector3.one * 3f);
            sceneView.Frame(focusBounds, false);
        }
    }

    private void OnGUI()
    {
        if (_boldButtonStyle == null)
        {
            _boldButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold
            };
        }

        HandleShortcuts();

        if (GUILayout.Button("Add Prefabs to Scene", GUILayout.Height(28)))
            OpenPrefabPicker();

        EditorGUILayout.Space(6);

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            EditorGUILayout.HelpBox(_statusMessage, _statusType);
            EditorGUILayout.Space(4);
        }

        DrawSceneEventsSection();
        EditorGUILayout.Space(12);
        DrawCreateAssetSection();
    }

    private void DrawSceneEventsSection()
    {
        EditorGUILayout.LabelField("Scene Sound Events", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Create SFXEvent GameObject", GUILayout.Height(25)))
            CreateSFXEventObject();

        if (GUILayout.Button("Refresh", GUILayout.Width(80), GUILayout.Height(25)))
        {
            RefreshSceneEvents();
            SetStatus($"Scene refreshed. Found {_sceneEvents.Length} SFXEvent(s).");
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        if (_sceneEvents == null || _sceneEvents.Length == 0)
        {
            EditorGUILayout.HelpBox("No SFXEvent components found in the current scene.", MessageType.Info);
            return;
        }

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.MaxHeight(260));

        foreach (SFXEvent sfxEvent in _sceneEvents)
        {
            if (sfxEvent == null) continue;

            bool isSelected = _selectedEvent == sfxEvent;
            GUI.backgroundColor = isSelected ? new Color(0.18f, 0.45f, 0.85f) : Color.white;

            EditorGUILayout.BeginHorizontal("box");
            GUI.backgroundColor = Color.white;

            if (GUILayout.Button("◎", GUILayout.Width(24)))
            {
                _selectedEvent = sfxEvent;
                FocusObjectInScene(sfxEvent.gameObject);
            }

            // Renames the scene GameObject with Undo support on Enter or focus loss
            EditorGUI.BeginChangeCheck();
            string newName = EditorGUILayout.DelayedTextField(sfxEvent.gameObject.name, GUILayout.Width(130));
            if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(newName))
            {
                string oldName = sfxEvent.gameObject.name;
                Undo.RecordObject(sfxEvent.gameObject, "Rename SFXEvent GameObject");
                sfxEvent.gameObject.name = newName;
                EditorUtility.SetDirty(sfxEvent.gameObject);
                _selectedEvent = sfxEvent;
                SetStatus($"Renamed '{oldName}' to '{newName}'.");
            }

            EditorGUI.BeginChangeCheck();
            AudioEventSO newSO = (AudioEventSO)EditorGUILayout.ObjectField(sfxEvent.AudioEvent, typeof(AudioEventSO), false);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(sfxEvent, "Assign AudioEventSO");
                sfxEvent.AudioEvent = newSO;
                EditorUtility.SetDirty(sfxEvent);
                SetStatus($"Updated AudioEventSO on '{sfxEvent.gameObject.name}'.");
            }

            if (GUILayout.Button("▶ / ■", GUILayout.Width(50)))
            {
                _selectedEvent = sfxEvent;
                TogglePreview(sfxEvent);
            }

            if (GUILayout.Button("P", _boldButtonStyle, GUILayout.Width(26)))
            {
                _selectedEvent = sfxEvent;
                CreatePrefabFromObject(sfxEvent.gameObject);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.LabelField("Shortcut: Press K or Space to play/stop the selected event.", EditorStyles.miniLabel);
    }

    // Draws serialized path/name fields and creates a new AudioEventSO asset
    private void DrawCreateAssetSection()
    {
        EditorGUILayout.LabelField("Create AudioEventSO Asset", EditorStyles.boldLabel);

        _windowSerializedObject.Update();
        EditorGUILayout.PropertyField(_savePathProp, new GUIContent("Folder Path"));
        EditorGUILayout.PropertyField(_assetNameProp, new GUIContent("Asset Name"));
        _windowSerializedObject.ApplyModifiedProperties();

        if (GUILayout.Button("Create AudioEventSO", GUILayout.Height(28)))
            CreateAudioEventAsset();
    }

    // Spawns a new GameObject with SFXEvent and registers it for Undo
    private void CreateSFXEventObject()
    {
        GameObject go = new GameObject("SFX_Event");
        SFXEvent sfxEvent = go.AddComponent<SFXEvent>();
        Undo.RegisterCreatedObjectUndo(go, "Create SFXEvent GameObject");

        _selectedEvent = sfxEvent;
        FocusObjectInScene(go);
        RefreshSceneEvents();
        SetStatus($"Created SFXEvent GameObject '{go.name}'.");
        ShowNotification(new GUIContent($"Created '{go.name}' in Scene"));
    }

    // Saves the target GameObject as a Prefab inside Assets/Prefabs
    private void CreatePrefabFromObject(GameObject target)
    {
        if (target == null) return;

        if (!Directory.Exists(PrefabsPath))
        {
            Directory.CreateDirectory(PrefabsPath);
            AssetDatabase.Refresh();
        }

        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(PrefabsPath, $"{target.name}.prefab"));
        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(target, prefabPath, InteractionMode.UserAction);

        if (prefab != null)
        {
            EditorGUIUtility.PingObject(prefab);
            SetStatus($"Prefab created at '{prefabPath}'.");
            ShowNotification(new GUIContent($"Prefab '{target.name}' created"));
        }
        else
        {
            SetStatus("Failed to create prefab.", MessageType.Error);
        }
    }

    // Opens a utility window to select which SFXEvent prefabs to instantiate
    private void OpenPrefabPicker()
    {
        if (!AssetDatabase.IsValidFolder(PrefabsPath))
        {
            SetStatus($"Folder '{PrefabsPath}' does not exist.", MessageType.Warning);
            ShowNotification(new GUIContent("Prefabs folder not found"));
            return;
        }

        SFXPrefabPickerWindow.Open(PrefabsPath, InstantiateSelectedPrefabs);
    }

    // Instantiates the prefabs chosen in the picker window with Undo support
    private void InstantiateSelectedPrefabs(List<GameObject> prefabs)
    {
        if (prefabs == null || prefabs.Count == 0) return;

        GameObject lastInstance = null;
        foreach (GameObject prefab in prefabs)
        {
            if (prefab == null) continue;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Add SFXEvent Prefab to Scene");
            lastInstance = instance;
        }

        if (lastInstance != null)
        {
            _selectedEvent = lastInstance.GetComponent<SFXEvent>();
            FocusObjectInScene(lastInstance);
        }

        RefreshSceneEvents();
        SetStatus($"Added {prefabs.Count} SFXEvent prefab(s) to the scene.");
        ShowNotification(new GUIContent($"Added {prefabs.Count} prefab(s) to Scene"));
        Repaint();
    }

    private void CreateAudioEventAsset()
    {
        if (string.IsNullOrWhiteSpace(_savePath) || string.IsNullOrWhiteSpace(_assetName))
        {
            SetStatus("Folder path and asset name cannot be empty.", MessageType.Warning);
            return;
        }

        if (!Directory.Exists(_savePath))
        {
            Directory.CreateDirectory(_savePath);
            AssetDatabase.Refresh();
        }

        AudioEventSO asset = CreateInstance<AudioEventSO>();
        string fullPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(_savePath, $"{_assetName}.asset"));

        AssetDatabase.CreateAsset(asset, fullPath);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
        SetStatus($"Created AudioEventSO at '{fullPath}'.");
        ShowNotification(new GUIContent($"Created {_assetName}.asset in the path"));
    }

    // Handles K and Space keys to toggle preview playback
    private void HandleShortcuts()
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown && !EditorGUIUtility.editingTextField)
        {
            if (e.keyCode == KeyCode.K || e.keyCode == KeyCode.Space)
            {
                SFXEvent targetEvent = _selectedEvent != null
                    ? _selectedEvent
                    : (Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<SFXEvent>() : null);

                TogglePreview(targetEvent);
                e.Use();
                Repaint();
            }
        }
    }

    private void TogglePreview(SFXEvent sfxEvent)
    {
        if (_previewSource == null) return;

        if (_previewSource.isPlaying)
        {
            _previewSource.Stop();
            SetStatus("Preview stopped.");
            return;
        }

        if (sfxEvent != null && sfxEvent.AudioEvent != null && sfxEvent.AudioEvent.SetupSource(_previewSource) > 0f)
        {
            _previewSource.Play();
            SetStatus($"Playing preview: '{sfxEvent.AudioEvent.name}'.");
        }
        else
        {
            SetStatus("Cannot play preview: no valid AudioEventSO assigned.", MessageType.Warning);
        }
    }
}

public class SFXPrefabPickerWindow : EditorWindow
{
    private readonly List<GameObject> _prefabs = new List<GameObject>();
    private readonly HashSet<GameObject> _selected = new HashSet<GameObject>();

    private string _folderPath;
    private Action<List<GameObject>> _onConfirm;
    private Vector2 _scrollPos;

    // Opens the floating prefab selector window
    public static void Open(string folderPath, Action<List<GameObject>> onConfirm)
    {
        SFXPrefabPickerWindow window = GetWindow<SFXPrefabPickerWindow>(true, "Select SFX Prefab", true);
        window.minSize = new Vector2(300, 320);
        window._folderPath = folderPath;
        window._onConfirm = onConfirm;
        window.LoadPrefabs();
        window.ShowUtility();
    }

    // Loads all prefabs containing an SFXEvent component from the target folder
    private void LoadPrefabs()
    {
        _prefabs.Clear();
        _selected.Clear();

        if (string.IsNullOrEmpty(_folderPath) || !AssetDatabase.IsValidFolder(_folderPath))
            return;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { _folderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && prefab.GetComponent<SFXEvent>() != null)
                _prefabs.Add(prefab);
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField($"SFXEvent Prefabs ({_folderPath})", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        if (_prefabs.Count == 0)
        {
            EditorGUILayout.HelpBox("No SFXEvent prefabs found in this folder.", MessageType.Info);
            return;
        }

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        foreach (GameObject prefab in _prefabs)
        {
            if (prefab == null) continue;

            EditorGUILayout.BeginHorizontal("box");

            bool isChecked = _selected.Contains(prefab);
            bool newChecked = EditorGUILayout.Toggle(isChecked, GUILayout.Width(18));
            if (newChecked != isChecked)
            {
                if (newChecked) _selected.Add(prefab);
                else _selected.Remove(prefab);
            }

            EditorGUILayout.LabelField(prefab.name);

            if (GUILayout.Button("+", GUILayout.Width(28)))
            {
                _onConfirm?.Invoke(new List<GameObject> { prefab });
                Close();
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.Space(6);

        EditorGUI.BeginDisabledGroup(_selected.Count == 0);
        if (GUILayout.Button($"Add Selected ({_selected.Count})", GUILayout.Height(28)))
        {
            _onConfirm?.Invoke(new List<GameObject>(_selected));
            Close();
            GUIUtility.ExitGUI();
        }
        EditorGUI.EndDisabledGroup();
    }
}
