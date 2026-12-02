#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ConfigurarEscenaCorte
{
    // ====== AJUSTA ESTOS NOMBRES SI ALGUNO ES DISTINTO EN TU ESCENA ======
    const string NOMBRE_TABLA = "UtensilioTabla_de_cortar";
    const string NOMBRE_CUCHILLO = "UtensilioCuchillo";
    const string NOMBRE_POLVO = "IngredientePolvo_de_hada";
    const string ESCENA_MEZCLA = "Kitchen";            // <- nombre de tu escena de mezcla

    // Orden de corte: { objeto en la escena, sprite variante en Project }
    static readonly string[,] ORDEN = {
        { "IngredienteCuerno_de_unicornio",    "VariaciónCuerno_de_unicornio" },
        { "IngredienteHierba_de_gnomo",        "VariaciónHierba_de_gnomo" },
        { "IngredienteLomo_de unicornio",      "VariaciónLomo_de_unicornio" },
        { "IngredientesChampiñones_salteados", "VariacionChampiñones" },
        { "IngredientesMandragora",            "VariaciónMandragora_picada" },
    };

    [MenuItem("Herramientas/Configurar escena de corte")]
    static void Configurar()
    {
        GameObject tabla = Buscar(NOMBRE_TABLA);
        GameObject cuchillo = Buscar(NOMBRE_CUCHILLO);
        GameObject polvo = Buscar(NOMBRE_POLVO);
        if (tabla == null || cuchillo == null || polvo == null) return;

        AsegurarCollider(tabla);
        AsegurarCollider(cuchillo);
        AsegurarCollider(polvo);

        // GestorCorte
        GameObject gestorObj = Buscar("GestorCorte", false);
        if (gestorObj == null) gestorObj = new GameObject("GestorCorte");
        CortarIngredientes gestor = gestorObj.GetComponent<CortarIngredientes>();
        if (gestor == null) gestor = gestorObj.AddComponent<CortarIngredientes>();

        SerializedObject so = new SerializedObject(gestor);
        so.FindProperty("tablaPicar").objectReferenceValue = tabla.GetComponent<Collider2D>();
        so.FindProperty("cuchillo").objectReferenceValue = cuchillo;
        so.FindProperty("escenaSiguiente").stringValue = ""; // la carga la botella

        SerializedProperty lista = so.FindProperty("ingredientes");
        lista.arraySize = ORDEN.GetLength(0);
        for (int i = 0; i < lista.arraySize; i++)
        {
            GameObject ing = Buscar(ORDEN[i, 0]);
            if (ing != null) AsegurarCollider(ing);

            SerializedProperty el = lista.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("objeto").objectReferenceValue = ing;
            el.FindPropertyRelative("spriteVariante").objectReferenceValue = BuscarSprite(ORDEN[i, 1]);
        }
        so.ApplyModifiedProperties();

        // Botella de polvo
        SacudirPolvo sacudir = polvo.GetComponent<SacudirPolvo>();
        if (sacudir == null) sacudir = polvo.AddComponent<SacudirPolvo>();
        SerializedObject sp = new SerializedObject(sacudir);
        sp.FindProperty("escenaSiguiente").stringValue = ESCENA_MEZCLA;
        sp.ApplyModifiedProperties();

        // Evento: al cortar todo -> SacudirPolvo.Activar()
        // (se limpia primero para no duplicar si ejecutas esto varias veces)
        int n = gestor.alCortarTodo.GetPersistentEventCount();
        for (int i = n - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(gestor.alCortarTodo, i);
        UnityEventTools.AddVoidPersistentListener(gestor.alCortarTodo, sacudir.Activar);

        EditorUtility.SetDirty(gestor);
        EditorUtility.SetDirty(sacudir);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Escena de corte configurada. Revisa GestorCorte en el Inspector y guarda la escena (Ctrl+S).");
    }

    static GameObject Buscar(string nombre, bool avisar = true)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == nombre && go.scene.IsValid() && go.scene == SceneManager.GetActiveScene())
                return go;
        }
        if (avisar) Debug.LogError($"No encontré '{nombre}' en la escena activa. Revisa el nombre en la Hierarchy.");
        return null;
    }

    static Sprite BuscarSprite(string nombre)
    {
        foreach (string guid in AssetDatabase.FindAssets(nombre + " t:Sprite"))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ruta))
            {
                if (o is Sprite s && s.name == nombre) return s;
            }
        }
        Debug.LogError($"No encontré el sprite '{nombre}' en Project.");
        return null;
    }

    static void AsegurarCollider(GameObject go)
    {
        if (go.GetComponent<Collider2D>() == null)
        {
            go.AddComponent<BoxCollider2D>();
            Debug.Log($"Agregué BoxCollider2D a '{go.name}'.");
        }
    }
}
#endif