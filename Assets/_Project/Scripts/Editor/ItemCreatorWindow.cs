using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Okno do tworzenia i edycji przedmiotów oraz broni: SurvivorGame → Kreator przedmiotów.
public class ItemCreatorWindow : EditorWindow
{
    private const string ItemsFolder = "Assets/_Project/Data/Items";
    private const string WeaponsFolder = "Assets/_Project/Data/Weapons";
    private const string PrefabsFolder = "Assets/_Project/Prefabs/Weapons";

    private ItemData original;      // edytowany asset; null = jeszcze niezapisany
    private ItemData draft;         // kopia robocza, na niej pracują pola
    private SerializedObject draftObject;
    private bool dirty;

    private bool inShop = true;
    private bool createPrefab;
    private WeaponBehaviour template;
    private Sprite weaponSprite;
    private float modelScale = 1f;
    private float modelAngle;
    private MeleeStyle meleeStyle;

    private List<ItemData> items = new();
    private string search = "";
    private Vector2 listScroll;
    private Vector2 formScroll;

    [MenuItem("SurvivorGame/Kreator przedmiotów")]
    private static void Open()
    {
        GetWindow<ItemCreatorWindow>("Kreator przedmiotów").minSize = new Vector2(760f, 520f);
    }

    private void OnEnable()
    {
        RefreshList();
        if (draft == null) NewDraft(false);
    }

    private void OnDisable()
    {
        if (draft != null) DestroyImmediate(draft);
        draft = null;
    }

    private void OnProjectChange()
    {
        RefreshList();
        Repaint();
    }

    private void RefreshList()
    {
        items = AssetDatabase.FindAssets("t:ItemData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(item => item != null)
            .OrderBy(item => item is WeaponData)
            .ThenBy(item => item.itemName)
            .ToList();
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        DrawList();
        DrawForm();
        EditorGUILayout.EndHorizontal();
    }

    // ---------- Lista po lewej ----------

    private void DrawList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(230f));

        if (GUILayout.Button("+ Nowy przedmiot") && ConfirmDiscard()) NewDraft(false);
        if (GUILayout.Button("+ Nowa broń") && ConfirmDiscard()) NewDraft(true);
        search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);

        listScroll = EditorGUILayout.BeginScrollView(listScroll, EditorStyles.helpBox);
        foreach (var item in items)
        {
            if (item == null) continue;
            if (search.Length > 0 && item.itemName.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

            string label = (item is WeaponData ? "⚔ " : "• ") + item.itemName;
            GUIStyle style = item == original ? EditorStyles.boldLabel : EditorStyles.label;
            if (GUILayout.Button(label, style) && item != original && ConfirmDiscard()) Load(item);
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical();
    }

    private bool ConfirmDiscard()
    {
        return !dirty || EditorUtility.DisplayDialog("Niezapisane zmiany", "Porzucić zmiany w bieżącym przedmiocie?", "Porzuć", "Anuluj");
    }

    // ---------- Wczytywanie ----------

    private void SetDraft(ItemData newDraft)
    {
        if (draft != null) DestroyImmediate(draft);
        draft = newDraft;
        draft.hideFlags = HideFlags.DontSave;
        draftObject = new SerializedObject(draft);
        dirty = false;
        GUI.FocusControl(null);
    }

    private void NewDraft(bool weapon)
    {
        original = null;
        SetDraft(weapon ? CreateInstance<WeaponData>() : CreateInstance<ItemData>());
        draft.itemName = weapon ? "Nowa broń" : "Nowy przedmiot";
        inShop = true;
        createPrefab = weapon;
        weaponSprite = null;
        template = null;

        if (weapon)
        {
            var first = items.OfType<WeaponData>().FirstOrDefault(w => w.weaponPrefab != null);
            if (first != null) UseTemplate(first.weaponPrefab);
        }
    }

    private void Load(ItemData item)
    {
        original = item;
        SetDraft(Instantiate(item));
        draft.name = item.name;
        inShop = IsInShop(item);
        createPrefab = false;
        weaponSprite = null;

        if (item is WeaponData weapon && weapon.weaponPrefab != null) UseTemplate(weapon.weaponPrefab);
        else template = null;
    }

    private void UseTemplate(WeaponBehaviour prefab)
    {
        template = prefab;
        if (prefab == null) return;

        Transform model = FindModel(prefab.transform);
        if (model != null)
        {
            modelScale = model.localScale.x;
            modelAngle = Mathf.DeltaAngle(0f, model.localEulerAngles.z);
        }

        if (prefab is MeleeWeapon melee) meleeStyle = melee.Style;
    }

    private static Transform FindModel(Transform root)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Model");
    }

    // ---------- Formularz ----------

    private void DrawForm()
    {
        EditorGUILayout.BeginVertical();
        formScroll = EditorGUILayout.BeginScrollView(formScroll);

        draftObject.Update();
        EditorGUI.BeginChangeCheck();

        Header("Podstawowe");
        Field("itemName", "Nazwa");
        Field("icon", "Ikona");
        Field("flavorText", "Opis fabularny");
        Field("basePrice", "Cena");
        if (draft is not WeaponData) Field("maxStacks", "Limit sztuk (0 = bez)");
        inShop = EditorGUILayout.Toggle("Dostępny w sklepie", inShop);

        DrawBonuses();
        if (draft is WeaponData) DrawWeapon();

        if (EditorGUI.EndChangeCheck()) dirty = true;
        draftObject.ApplyModifiedPropertiesWithoutUndo();

        Header("Podgląd opisu w sklepie");
        var preview = new GUIStyle(EditorStyles.helpBox) { richText = true, fontSize = 12 };
        GUILayout.Label(Description(), preview);

        EditorGUILayout.EndScrollView();
        DrawActions();
        EditorGUILayout.EndVertical();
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

    private void DrawBonuses()
    {
        Header("Bonusy");
        SerializedProperty list = draftObject.FindProperty("bonuses");
        string[] statNames = System.Enum.GetValues(typeof(StatType)).Cast<StatType>().Select(StatText.DisplayName).ToArray();
        string[] typeNames = { "Stała wartość", "Procent", "Mnożnik" };

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty bonus = list.GetArrayElementAtIndex(i);
            SerializedProperty stat = bonus.FindPropertyRelative("stat");
            SerializedProperty type = bonus.FindPropertyRelative("type");
            SerializedProperty value = bonus.FindPropertyRelative("value");

            EditorGUILayout.BeginHorizontal();
            stat.enumValueIndex = EditorGUILayout.Popup(stat.enumValueIndex, statNames);
            type.enumValueIndex = EditorGUILayout.Popup(type.enumValueIndex, typeNames, GUILayout.Width(110f));

            // Procenty wpisuje się jako 10 = 10%, w assecie zapisują się jako 0.1.
            bool percent = type.enumValueIndex != (int)ModifierType.Flat || stat.enumValueIndex == (int)StatType.DamagePercent;
            float scale = percent ? 100f : 1f;
            EditorGUI.BeginChangeCheck();
            float shown = EditorGUILayout.FloatField(value.floatValue * scale, GUILayout.Width(70f));
            if (EditorGUI.EndChangeCheck()) value.floatValue = shown / scale;
            GUILayout.Label(percent ? "%" : " ", GUILayout.Width(16f));

            bool remove = GUILayout.Button("✕", GUILayout.Width(24f));
            EditorGUILayout.EndHorizontal();

            if (remove)
            {
                list.DeleteArrayElementAtIndex(i);
                GUI.changed = true;
                break;
            }
        }

        if (GUILayout.Button("+ Dodaj bonus", GUILayout.Width(140f)))
        {
            list.arraySize++;
            GUI.changed = true;
        }
    }

    private void DrawWeapon()
    {
        Header("Broń");
        SerializedProperty hands = draftObject.FindProperty("handsRequired");
        hands.intValue = EditorGUILayout.IntPopup("Ręce", hands.intValue, new[] { "Jednoręczna", "Dwuręczna" }, new[] { 1, 2 });
        Field("baseDamage", "Obrażenia bazowe");
        Field("scalingAttribute", "Skaluje się z");
        Field("scalingCoefficient", "Mnożnik skalowania (1 = 100%)");
        Field("cooldown", "Przerwa między atakami (s)");
        Field("range", "Zasięg");
        Field("fireSound", "Dźwięk ataku");

        Header("Wygląd i zachowanie");
        createPrefab = EditorGUILayout.Toggle("Utwórz nowy prefab", createPrefab);

        if (createPrefab)
        {
            var picked = (WeaponBehaviour)EditorGUILayout.ObjectField("Wzór (kopiowany prefab)", template, typeof(WeaponBehaviour), false);
            if (picked != template) UseTemplate(picked);

            weaponSprite = (Sprite)EditorGUILayout.ObjectField("Grafika (puste = ikona)", weaponSprite, typeof(Sprite), false);
            modelScale = EditorGUILayout.FloatField("Rozmiar grafiki", modelScale);
            modelAngle = EditorGUILayout.Slider("Obrót grafiki", modelAngle, -180f, 180f);
            if (template is MeleeWeapon)
                meleeStyle = (MeleeStyle)EditorGUILayout.Popup("Styl ataku", (int)meleeStyle, new[] { "Zamach po łuku", "Pchnięcie" });
        }
        else
        {
            Field("weaponPrefab", "Prefab broni");
        }

        WeaponBehaviour behaviour = createPrefab ? template : ((WeaponData)draft).weaponPrefab;
        bool melee = behaviour is MeleeWeapon;
        bool sweep = melee && (createPrefab ? meleeStyle : ((MeleeWeapon)behaviour).Style) == MeleeStyle.Sweep;

        if (sweep) Field("arcAngle", "Kąt zamachu");
        if (behaviour is ProjectileWeapon)
        {
            Field("projectilePrefab", "Pocisk");
            Field("projectileSpeed", "Prędkość pocisku");
            Field("projectileLifetime", "Czas życia pocisku (s)");
        }
    }

    private string Description()
    {
        // Dla nowego prefabu opis korzysta ze wzoru, więc styl ataku może się różnić dopiero po zapisie.
        if (draft is WeaponData weapon && createPrefab)
        {
            WeaponBehaviour previous = weapon.weaponPrefab;
            weapon.weaponPrefab = template;
            string text = weapon.GetDescription();
            weapon.weaponPrefab = previous;
            return text;
        }
        return draft.GetDescription();
    }

    // ---------- Zapis ----------

    private string Problem()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Wyjdź z Play Mode, żeby zapisać.";
        if (string.IsNullOrWhiteSpace(draft.itemName)) return "Podaj nazwę.";

        if (draft is WeaponData weapon)
        {
            WeaponBehaviour behaviour = createPrefab ? template : weapon.weaponPrefab;
            if (behaviour == null) return createPrefab ? "Wybierz wzór prefabu." : "Wybierz prefab broni.";
            if (behaviour is ProjectileWeapon && weapon.projectilePrefab == null) return "Broń dystansowa potrzebuje pocisku.";
            if (weapon.cooldown <= 0f) return "Przerwa między atakami musi być większa od 0.";
        }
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
                draft.itemName += " (kopia)";
                dirty = true;
                GUI.FocusControl(null);
            }
            if (GUILayout.Button("Pokaż plik", GUILayout.Width(90f), GUILayout.Height(30f)))
                EditorGUIUtility.PingObject(original);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void Save()
    {
        string baseName = string.Join("", draft.itemName.Trim().Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');

        if (draft is WeaponData weapon && createPrefab)
        {
            weapon.weaponPrefab = CreatePrefab(baseName, weaponSprite != null ? weaponSprite : weapon.icon);
            if (weapon.weaponPrefab == null) return;
            createPrefab = false;
        }

        ItemData asset = original;
        if (asset == null)
        {
            bool isWeapon = draft is WeaponData;
            string folder = isWeapon ? WeaponsFolder : ItemsFolder;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{(isWeapon ? "WeaponData" : "Item")}_{baseName}.asset");

            asset = Instantiate(draft);
            asset.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(asset, path);
        }
        else
        {
            Undo.RecordObject(asset, "Edycja przedmiotu");
            string assetName = asset.name;
            EditorUtility.CopySerialized(draft, asset);
            asset.name = assetName;
            asset.hideFlags = HideFlags.None;
            EditorUtility.SetDirty(asset);
        }

        AssetDatabase.SaveAssets();
        SetShop(asset, inShop);
        RefreshList();

        bool shopChoice = inShop;
        Load(asset);
        inShop = shopChoice;
        ShowNotification(new GUIContent("Zapisano"));
    }

    private WeaponBehaviour CreatePrefab(string baseName, Sprite sprite)
    {
        string path = AssetDatabase.GenerateUniqueAssetPath($"{PrefabsFolder}/Weapon_{baseName}.prefab");
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(template), path))
        {
            Debug.LogError($"Nie udało się skopiować prefabu do {path}.");
            return null;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform model = FindModel(contents.transform);
            if (model != null)
            {
                model.localScale = new Vector3(modelScale, modelScale, 1f);
                model.localRotation = Quaternion.Euler(0f, 0f, modelAngle);
                if (sprite != null && model.TryGetComponent<SpriteRenderer>(out var renderer))
                {
                    renderer.sprite = sprite;
                    renderer.color = Color.white;
                }
            }
            else Debug.LogWarning($"{path}: brak obiektu „Model”, grafika nie została zmieniona.");

            if (contents.TryGetComponent<MeleeWeapon>(out var melee))
            {
                var serialized = new SerializedObject(melee);
                serialized.FindProperty("style").enumValueIndex = (int)meleeStyle;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<WeaponBehaviour>();
    }

    // ---------- Sklep ----------

    private static SerializedProperty ShopPool(out ShopController shop)
    {
        shop = FindAnyObjectByType<ShopController>();
        return shop == null ? null : new SerializedObject(shop).FindProperty("itemPool");
    }

    private static int IndexIn(SerializedProperty pool, ItemData item)
    {
        for (int i = 0; i < pool.arraySize; i++)
            if (pool.GetArrayElementAtIndex(i).objectReferenceValue == item) return i;
        return -1;
    }

    private static bool IsInShop(ItemData item)
    {
        SerializedProperty pool = ShopPool(out _);
        return pool != null && IndexIn(pool, item) >= 0;
    }

    private static void SetShop(ItemData item, bool wanted)
    {
        SerializedProperty pool = ShopPool(out ShopController shop);
        if (pool == null)
        {
            Debug.LogWarning("Brak ShopController w otwartej scenie: lista sklepu nie została zmieniona.");
            return;
        }

        int index = IndexIn(pool, item);
        if (wanted == (index >= 0)) return;

        if (wanted)
        {
            pool.arraySize++;
            pool.GetArrayElementAtIndex(pool.arraySize - 1).objectReferenceValue = item;
        }
        else
        {
            pool.GetArrayElementAtIndex(index).objectReferenceValue = null;
            pool.DeleteArrayElementAtIndex(index);
        }

        pool.serializedObject.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        Debug.Log("Zmieniono listę sklepu. Zapisz scenę (Ctrl+S).", shop);
    }
}
