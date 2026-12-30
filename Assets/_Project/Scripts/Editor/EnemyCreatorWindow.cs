using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Okno do tworzenia i edycji przeciwników: SurvivorGame → Kreator przeciwników.
public class EnemyCreatorWindow : EditorWindow
{
    private const string DataFolder = "Assets/_Project/Data";
    private const string PrefabsFolder = "Assets/_Project/Prefabs";
    private const string MovementFolder = "Assets/_Project/Data/Movement";
    private const string AttacksFolder = "Assets/_Project/Data/Attacks";

    private static readonly string[] PartNames = { "Body", "Head", "Hand_Back", "Hand_Front" };
    private static readonly string[] PartLabels = { "Tułów", "Głowa", "Tylna dłoń", "Przednia dłoń" };

    private EnemyData original;   // edytowany asset; null = jeszcze niezapisany
    private EnemyData draft;      // kopia robocza
    private SerializedObject draftObject;
    private bool dirty;

    // Wygląd (zapisywany w prefabie)
    private bool createPrefab;
    private EnemyController basePrefab;
    private Color tint = Color.white;
    private Color loadedTint = Color.white; // kolor nadpisuje części tylko, gdy go zmienisz
    private float size = 0.5f;
    private float mass = 1f;
    private readonly Sprite[] sprites = new Sprite[PartNames.Length];

    // Występowanie w misji
    private MissionData mission;
    private readonly List<bool> inRound = new();
    private readonly List<float> roundWeight = new();

    private List<EnemyData> enemies = new();
    private List<EnemyMovementBehaviour> behaviours = new();
    private List<EnemyAttackBehaviour> attacks = new();

    private Object openSettings; // asset zachowania lub ataku z rozwiniętymi ustawieniami
    private Editor settingsEditor;
    private Vector2 listScroll;
    private Vector2 formScroll;

    [MenuItem("SurvivorGame/Kreator przeciwników")]
    private static void Open()
    {
        GetWindow<EnemyCreatorWindow>("Kreator przeciwników").minSize = new Vector2(760f, 560f);
    }

    private void OnEnable()
    {
        RefreshLists();
        if (mission == null) mission = FindAll<MissionData>().FirstOrDefault();
        if (draft == null) NewDraft();
    }

    private void OnDisable()
    {
        if (draft != null) DestroyImmediate(draft);
        if (settingsEditor != null) DestroyImmediate(settingsEditor);
        draft = null;
    }

    private void OnProjectChange()
    {
        RefreshLists();
        Repaint();
    }

    private static List<T> FindAll<T>() where T : Object
    {
        return AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(asset => asset != null)
            .OrderBy(asset => asset.name)
            .ToList();
    }

    private void RefreshLists()
    {
        enemies = FindAll<EnemyData>();
        behaviours = FindAll<EnemyMovementBehaviour>();
        attacks = FindAll<EnemyAttackBehaviour>();
    }

    private void OnGUI()
    {
        if (draft == null) NewDraft();

        EditorGUILayout.BeginHorizontal();
        DrawList();
        DrawForm();
        EditorGUILayout.EndHorizontal();
    }

    // ---------- Lista po lewej ----------

    private void DrawList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(200f));

        if (GUILayout.Button("+ Nowy przeciwnik") && ConfirmDiscard())
        {
            NewDraft();
            GUIUtility.ExitGUI();
        }

        listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;

            GUIStyle style = enemy == original ? EditorStyles.boldLabel : EditorStyles.label;
            if (GUILayout.Button(enemy.enemyName, style) && enemy != original && ConfirmDiscard())
            {
                Load(enemy);
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical();
    }

    private bool ConfirmDiscard()
    {
        return !dirty || EditorUtility.DisplayDialog("Niezapisane zmiany", "Porzucić zmiany w bieżącym przeciwniku?", "Porzuć", "Anuluj");
    }

    // ---------- Wczytywanie ----------

    private void SetDraft(EnemyData newDraft)
    {
        if (draft != null) DestroyImmediate(draft);
        draft = newDraft;
        draft.hideFlags = HideFlags.DontSave;
        draftObject = new SerializedObject(draft);
        dirty = false;
        GUI.FocusControl(null);
    }

    private void NewDraft()
    {
        original = null;
        SetDraft(CreateInstance<EnemyData>());
        draft.enemyName = "Nowy przeciwnik";

        var chase = behaviours.FirstOrDefault(b => b is ChaseBehaviour);
        if (chase != null) draft.movement.behaviours.Add(new WeightedMovement { behaviour = chase, weight = 1f });

        createPrefab = true;
        var source = enemies.FirstOrDefault(e => e.prefab != null);
        basePrefab = source != null ? source.prefab : null;
        ReadLook(basePrefab);
        ReadMission();
    }

    private void Load(EnemyData enemy)
    {
        original = enemy;
        SetDraft(Instantiate(enemy));
        createPrefab = enemy.prefab == null;
        basePrefab = enemy.prefab;
        ReadLook(enemy.prefab);
        ReadMission();
    }

    private static Transform FindPart(Transform root, string part)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == part);
    }

    private void ReadLook(EnemyController prefab)
    {
        for (int i = 0; i < sprites.Length; i++) sprites[i] = null;
        if (prefab == null) return;

        size = prefab.transform.localScale.x;
        if (prefab.TryGetComponent<Rigidbody2D>(out var body)) mass = body.mass;

        for (int i = 0; i < PartNames.Length; i++)
        {
            Transform part = FindPart(prefab.transform, PartNames[i]);
            if (part == null || !part.TryGetComponent<SpriteRenderer>(out var renderer)) continue;

            sprites[i] = renderer.sprite;
            if (i == 0) tint = loadedTint = renderer.color;
        }
    }

    private void ReadMission()
    {
        inRound.Clear();
        roundWeight.Clear();
        if (mission == null) return;

        foreach (var round in mission.rounds)
        {
            var entry = original != null ? round.enemies.FirstOrDefault(e => e.enemy == original) : null;
            inRound.Add(entry != null);
            roundWeight.Add(entry != null ? entry.weight : 0.2f);
        }
    }

    // ---------- Formularz ----------

    private void DrawForm()
    {
        EditorGUILayout.BeginVertical();
        formScroll = EditorGUILayout.BeginScrollView(formScroll);

        EditorGUI.BeginChangeCheck();
        draftObject.Update();

        Header("Podstawowe");
        Field("enemyName", "Nazwa");
        Field("maxHealth", "Życie");
        Field("moveSpeed", "Prędkość (gracz ma ok. 5)");
        bool touch = EditorGUILayout.Toggle("Rani dotykiem", draft.dealsContactDamage);
        if (touch != draft.dealsContactDamage)
        {
            draftObject.ApplyModifiedPropertiesWithoutUndo();
            draft.dealsContactDamage = touch;
            Redraw();
        }
        if (touch) Field("contactDamage", "Obrażenia od dotyku");
        Field("groupSize", "Ile naraz (rój)");
        Field("lifetime", "Znika po (s), 0 = nigdy");

        Header("Nagroda");
        Field("goldDropChance", "Szansa na złoto");
        Field("goldMin", "Złoto od");
        Field("goldMax", "Złoto do");
        draftObject.ApplyModifiedPropertiesWithoutUndo();

        DrawLook();
        DrawMovement();
        DrawAttack();
        DrawMission();

        // Zmiany w rozwiniętych ustawieniach assetów liczą się osobno (zapisują się od razu).
        if (EditorGUI.EndChangeCheck()) dirty = true;
        DrawSettings();

        EditorGUILayout.EndScrollView();
        DrawActions();
        EditorGUILayout.EndVertical();
    }

    // Po zmianie, która dodaje lub usuwa pola, okno trzeba narysować od nowa.
    private void Redraw()
    {
        dirty = true;
        Repaint();
        GUIUtility.ExitGUI();
    }

    private static void Header(string text)
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    private void Field(string property, string label)
    {
        EditorGUILayout.PropertyField(draftObject.FindProperty(property), new GUIContent(label));
    }

    private void DrawLook()
    {
        Header("Wygląd");
        bool wantNew = EditorGUILayout.Toggle("Utwórz nowy prefab", createPrefab);
        if (wantNew != createPrefab)
        {
            createPrefab = wantNew;
            Redraw();
        }

        if (createPrefab)
        {
            var picked = (EnemyController)EditorGUILayout.ObjectField("Wzór (kopiowany prefab)", basePrefab, typeof(EnemyController), false);
            if (picked != basePrefab)
            {
                basePrefab = picked;
                ReadLook(picked);
            }
        }
        else
        {
            Field("prefab", "Prefab");
            draftObject.ApplyModifiedPropertiesWithoutUndo();
            if (draft.prefab != basePrefab)
            {
                basePrefab = draft.prefab;
                ReadLook(basePrefab);
            }
            if (enemies.Any(e => e != original && e != null && e.prefab == draft.prefab))
                EditorGUILayout.HelpBox("Ten prefab ma też inny przeciwnik: zmiana wyglądu dotknie obu.", MessageType.Info);
        }

        tint = EditorGUILayout.ColorField("Kolor", tint);
        size = EditorGUILayout.Slider("Rozmiar", size, 0.1f, 1.5f);
        mass = EditorGUILayout.FloatField("Masa (trudniej przepchnąć)", mass);
        for (int i = 0; i < sprites.Length; i++)
            sprites[i] = (Sprite)EditorGUILayout.ObjectField(PartLabels[i], sprites[i], typeof(Sprite), false,
                                                            GUILayout.Height(EditorGUIUtility.singleLineHeight));
    }

    private static string Title(ScriptableObject asset)
    {
        var menu = asset.GetType().GetCustomAttribute<CreateAssetMenuAttribute>();
        string kind = menu != null ? menu.menuName.Split('/').Last() : asset.GetType().Name;
        return $"{kind}  ({asset.name})";
    }

    private void DrawMovement()
    {
        Header("Ruch (można łączyć kilka)");
        List<WeightedMovement> list = draft.movement.behaviours;

        foreach (var behaviour in behaviours)
        {
            if (behaviour == null) continue;
            WeightedMovement entry = list.FirstOrDefault(e => e.behaviour == behaviour);

            EditorGUILayout.BeginHorizontal();
            bool used = EditorGUILayout.ToggleLeft(Title(behaviour), entry != null, GUILayout.Width(250f));
            if (used != (entry != null))
            {
                if (used) list.Add(new WeightedMovement { behaviour = behaviour, weight = 1f });
                else list.Remove(entry);
                Redraw();
            }

            if (used) entry.weight = EditorGUILayout.Slider(entry.weight, 0f, 2f);
            else GUILayout.FlexibleSpace();

            SettingsButtons(behaviour, MovementFolder, copy =>
            {
                if (entry != null) entry.behaviour = (EnemyMovementBehaviour)copy;
            });
            EditorGUILayout.EndHorizontal();
        }

        draft.movement.acceleration = Mathf.Max(0.1f, EditorGUILayout.FloatField("Przyspieszenie (mniej = ociężały)", draft.movement.acceleration));
        draft.movement.turnSpeed = Mathf.Max(1f, EditorGUILayout.FloatField("Skręt °/s (mniej = szerokie łuki)", draft.movement.turnSpeed));

        if (list.Count == 0)
            EditorGUILayout.HelpBox("Bez zaznaczonych zachowań przeciwnik po prostu goni gracza.", MessageType.Info);
        if (list.Count(e => e.behaviour is ChaseBehaviour or InterceptBehaviour or FleeBehaviour or KeepDistanceBehaviour) > 1)
            EditorGUILayout.HelpBox("Pościg, Wyprzedzanie, Ucieczka i Trzymanie dystansu to ruchy główne. Kilka naraz będzie się ze sobą kłócić.", MessageType.Warning);
    }

    private void DrawAttack()
    {
        Header("Atak (poza dotykiem)");
        var names = new List<string> { "Brak" };
        names.AddRange(attacks.Select(a => a != null ? Title(a) : "-"));

        int index = attacks.IndexOf(draft.attack) + 1;
        EditorGUILayout.BeginHorizontal();
        int picked = EditorGUILayout.Popup(index, names.ToArray());
        if (picked != index)
        {
            draft.attack = picked == 0 ? null : attacks[picked - 1];
            Redraw();
        }
        if (draft.attack != null) SettingsButtons(draft.attack, AttacksFolder, copy => draft.attack = (EnemyAttackBehaviour)copy);
        EditorGUILayout.EndHorizontal();
    }

    // Przyciski przy zachowaniu i ataku: podgląd ustawień oraz własna kopia.
    private void SettingsButtons(ScriptableObject asset, string folder, System.Action<ScriptableObject> onCopied)
    {
        if (GUILayout.Button("Ustawienia", EditorStyles.miniButton, GUILayout.Width(80f)))
        {
            openSettings = openSettings == asset ? null : asset;
            GUIUtility.ExitGUI(); // samo zajrzenie w ustawienia nie jest zmianą przeciwnika
        }

        if (GUILayout.Button("Kopia", EditorStyles.miniButton, GUILayout.Width(50f)))
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{asset.name}_{FileName(draft.enemyName)}.asset");
            if (AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(asset), path))
            {
                var copy = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                onCopied(copy);
                openSettings = copy;
                dirty = true;
                RefreshLists();
                GUIUtility.ExitGUI();
            }
        }
    }

    private void DrawSettings()
    {
        if (openSettings == null) return;

        Header("Ustawienia: " + openSettings.name);
        EditorGUILayout.HelpBox("Ten asset jest wspólny: zmiany działają od razu u wszystkich przeciwników, którzy go używają. " +
                                "Jeśli ma dotyczyć tylko tego jednego, użyj przycisku „Kopia”.", MessageType.Info);
        Editor.CreateCachedEditor(openSettings, null, ref settingsEditor);
        settingsEditor.OnInspectorGUI();
    }

    private void DrawMission()
    {
        Header("Występowanie w misji");
        var picked = (MissionData)EditorGUILayout.ObjectField("Misja", mission, typeof(MissionData), false);
        if (picked != mission || (mission != null && inRound.Count != mission.rounds.Count))
        {
            mission = picked;
            ReadMission();
        }
        if (mission == null) return;

        for (int i = 0; i < mission.rounds.Count; i++)
        {
            float others = mission.rounds[i].enemies.Where(e => e.enemy != null && e.enemy != original).Sum(e => e.weight);

            EditorGUILayout.BeginHorizontal();
            bool wanted = EditorGUILayout.ToggleLeft($"Runda {i + 1}", inRound[i], GUILayout.Width(100f));
            if (wanted != inRound[i])
            {
                inRound[i] = wanted;
                Redraw();
            }
            if (inRound[i])
            {
                roundWeight[i] = Mathf.Max(0f, EditorGUILayout.FloatField(roundWeight[i], GUILayout.Width(60f)));
                float total = others + roundWeight[i];
                GUILayout.Label(total > 0f ? $"waga ≈ {roundWeight[i] / total:P0} losowań" : "waga 0 = nie pojawi się");
            }
            EditorGUILayout.EndHorizontal();
        }

        if (!inRound.Contains(true))
            EditorGUILayout.HelpBox("Przeciwnik nie jest w żadnej rundzie, więc nie pojawi się w grze.", MessageType.Info);
    }

    // ---------- Zapis ----------

    private string Problem()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Wyjdź z Play Mode, żeby zapisać.";
        if (string.IsNullOrWhiteSpace(draft.enemyName)) return "Podaj nazwę.";
        if (createPrefab && basePrefab == null) return "Wybierz wzór prefabu.";
        if (!createPrefab && draft.prefab == null) return "Wybierz prefab.";
        if (draft.maxHealth <= 0f) return "Życie musi być większe od 0.";
        if (draft.goldMax < draft.goldMin) return "„Złoto do” nie może być mniejsze niż „Złoto od”.";
        return null;
    }

    private void DrawActions()
    {
        string problem = Problem();
        if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(problem != null))
        {
            if (GUILayout.Button(original == null ? "Utwórz" : "Zapisz zmiany", GUILayout.Height(30f)))
            {
                Save();
                GUIUtility.ExitGUI();
            }
        }

        using (new EditorGUI.DisabledScope(original == null))
        {
            if (GUILayout.Button("Duplikuj", GUILayout.Width(90f), GUILayout.Height(30f)))
            {
                original = null;
                draft.enemyName += " (kopia)";
                createPrefab = true;
                dirty = true;
                GUI.FocusControl(null);
            }
            if (GUILayout.Button("Pokaż plik", GUILayout.Width(90f), GUILayout.Height(30f)))
                EditorGUIUtility.PingObject(original);
        }
        EditorGUILayout.EndHorizontal();
    }

    private static string FileName(string name)
    {
        return string.Join("", name.Trim().Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');
    }

    private void Save()
    {
        string baseName = FileName(draft.enemyName);

        // Kolejność ma znaczenie: najpierw prefab, potem dane, które na niego wskazują.
        if (createPrefab)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{PrefabsFolder}/Enemy_{baseName}.prefab");
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(basePrefab), path))
            {
                Debug.LogError($"Nie udało się skopiować prefabu do {path}.");
                return;
            }
            draft.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<EnemyController>();
        }

        EnemyData asset = original;
        if (asset == null)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{DataFolder}/EnemyData_{baseName}.asset");
            asset = Instantiate(draft);
            asset.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(asset, path);
        }
        else
        {
            Undo.RecordObject(asset, "Edycja przeciwnika");
            string assetName = asset.name;
            EditorUtility.CopySerialized(draft, asset);
            asset.name = assetName;
            asset.hideFlags = HideFlags.None;
            EditorUtility.SetDirty(asset);
        }

        ApplyLook(asset);
        SaveMission(asset);
        AssetDatabase.SaveAssets();
        RefreshLists();
        Load(asset);
        ShowNotification(new GUIContent("Zapisano"));
    }

    private void ApplyLook(EnemyData data)
    {
        string path = AssetDatabase.GetAssetPath(data.prefab);
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            contents.transform.localScale = new Vector3(size, size, 1f);
            if (contents.TryGetComponent<Rigidbody2D>(out var body)) body.mass = Mathf.Max(0.01f, mass);

            for (int i = 0; i < PartNames.Length; i++)
            {
                Transform part = FindPart(contents.transform, PartNames[i]);
                if (part == null || !part.TryGetComponent<SpriteRenderer>(out var renderer)) continue;

                if (tint != loadedTint) renderer.color = tint;
                if (sprites[i] != null) renderer.sprite = sprites[i];
            }

            // Prefab wskazuje swoje dane (używane, gdy wroga postawisz ręcznie na scenie).
            var controller = new SerializedObject(contents.GetComponent<EnemyController>());
            controller.FindProperty("data").objectReferenceValue = data;
            controller.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private void SaveMission(EnemyData data)
    {
        if (mission == null || inRound.Count != mission.rounds.Count) return;

        Undo.RecordObject(mission, "Przeciwnik w misji");
        for (int i = 0; i < mission.rounds.Count; i++)
        {
            List<EnemySpawnEntry> entries = mission.rounds[i].enemies;
            EnemySpawnEntry entry = entries.FirstOrDefault(e => e.enemy == data);

            if (!inRound[i]) entries.RemoveAll(e => e.enemy == data);
            else if (entry != null) entry.weight = roundWeight[i];
            else entries.Add(new EnemySpawnEntry { enemy = data, weight = roundWeight[i] });
        }
        EditorUtility.SetDirty(mission);
    }
}
