using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// TYMCZASOWE: wybór broni przed rozpoczęciem misji (do testów).
// Celowo na prostym IMGUI i bez zmian w scenie: żeby się tego pozbyć, wystarczy usunąć ten plik.
public class TempWeaponSelect : MonoBehaviour
{
    private Equipment equipment;
    private GameMenu menu;
    private readonly List<WeaponData> available = new();
    private readonly List<WeaponData> chosen = new();
    private bool shown;
    private float previousTimeScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register()
    {
        // Domain Reload jest wyłączony, więc najpierw odpinamy stary wpis.
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        Create();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Create();

    private static void Create()
    {
        if (FindAnyObjectByType<Equipment>() == null || FindAnyObjectByType<TempWeaponSelect>() != null) return;
        new GameObject(nameof(TempWeaponSelect)).AddComponent<TempWeaponSelect>();
    }

    private void Start()
    {
        equipment = FindAnyObjectByType<Equipment>();
        menu = FindAnyObjectByType<GameMenu>();
        available.AddRange(FindWeapons());
    }

    private static IEnumerable<WeaponData> FindWeapons()
    {
#if UNITY_EDITOR
        // W edytorze pokazujemy wszystkie bronie z projektu, także świeżo utworzone.
        return UnityEditor.AssetDatabase.FindAssets("t:WeaponData")
            .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)))
            .Where(weapon => weapon != null && weapon.weaponPrefab != null);
#else
        // W zbudowanej grze: bronie z puli sklepu.
        var shop = FindAnyObjectByType<ShopController>();
        return shop != null ? shop.ItemPool.OfType<WeaponData>() : Enumerable.Empty<WeaponData>();
#endif
    }

    private void Update()
    {
        // Czekamy, aż gracz zamknie menu startowe.
        if (shown || (menu != null && menu.IsOpen) || Time.timeScale <= 0f) return;

        shown = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        chosen.Clear();
        chosen.AddRange(equipment.Weapons.Select(weapon => weapon.WeaponData));
    }

    private int UsedHands => chosen.Sum(weapon => weapon.handsRequired);

    private void Confirm()
    {
        foreach (var weapon in equipment.Weapons.ToList()) equipment.Unequip(weapon);
        foreach (var data in chosen) equipment.TryEquip(data);

        Time.timeScale = previousTimeScale;
        Destroy(gameObject);
    }

    private void OnGUI()
    {
        if (!shown || (menu != null && menu.IsOpen)) return;

        // Skala względem wysokości 720, żeby okno wyglądało podobnie w każdej rozdzielczości.
        float scale = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float width = 420f;
        float height = 200f + available.Count * 44f;
        var area = new Rect((Screen.width / scale - width) * 0.5f, (720f - height) * 0.5f, width, height);

        GUI.Box(area, GUIContent.none);
        GUI.Box(area, GUIContent.none); // drugi raz, żeby tło było mniej przezroczyste
        GUILayout.BeginArea(new Rect(area.x + 20f, area.y + 14f, area.width - 40f, area.height - 28f));

        GUILayout.Label($"Wybierz broń (zajęte ręce: {UsedHands}/{Equipment.HandSlots})");

        foreach (var weapon in available)
        {
            GUI.enabled = UsedHands + weapon.handsRequired <= Equipment.HandSlots;
            string hands = weapon.handsRequired >= 2 ? "dwuręczna" : "jednoręczna";
            if (GUILayout.Button($"{weapon.itemName} ({hands})", GUILayout.Height(40f))) chosen.Add(weapon);
        }
        GUI.enabled = true;

        GUILayout.Space(8f);
        GUILayout.Label("W dłoniach: " + (chosen.Count == 0 ? "nic" : string.Join(", ", chosen.Select(w => w.itemName))));

        if (GUILayout.Button("Wyczyść", GUILayout.Height(32f))) chosen.Clear();

        GUI.enabled = chosen.Count > 0;
        if (GUILayout.Button("Graj", GUILayout.Height(44f))) Confirm();
        GUI.enabled = true;

        GUILayout.EndArea();
    }
}
