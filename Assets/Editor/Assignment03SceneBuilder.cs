using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Сборка сцены задания №3 — самолёт «Кукурузник».
/// Меню: Course → Build Assignment 03.
/// </summary>
public static class Assignment03SceneBuilder
{
    const string ScenePath = "Assets/Scenes/03-Plane.unity";

    [MenuItem("Course/Build Assignment 03")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildLight();
        BuildGround();

        var plane = BuildPlane();
        BuildCamera(plane.transform);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("[Course] Assignment 03 scene built: " + ScenePath);
    }

    static void BuildLight()
    {
        var go = new GameObject("Directional Light");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.96f, 0.88f);
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    static Material MakeMaterial(string name, Color color, float smoothness = 0.4f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    static PhysicsMaterial MakeLowFriction()
    {
        var pm = new PhysicsMaterial("LowFriction");
        pm.dynamicFriction = 0.02f;
        pm.staticFriction = 0.02f;
        pm.bounciness = 0f;
        return pm;
    }

    static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, PhysicsMaterial phys = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (phys != null)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) col.sharedMaterial = phys;
        }
        return go;
    }

    static void BuildGround()
    {
        var groundMat = MakeMaterial("Ground", new Color(0.25f, 0.35f, 0.22f));
        var roadMat = MakeMaterial("Runway", new Color(0.16f, 0.16f, 0.17f), 0.25f);
        var lineMat = MakeMaterial("RunwayLine", new Color(0.92f, 0.92f, 0.9f), 0.3f);
        var phys = MakeLowFriction();

        // Земля (верхняя грань на y = 0), материал с малым трением
        var ground = MakeBox("Ground", null, new Vector3(0f, -0.5f, 500f), new Vector3(4000f, 1f, 6000f), groundMat, phys);

        // Взлётная полоса вдоль +Z
        MakeBox("Runway", null, new Vector3(0f, 0.011f, 40f), new Vector3(6f, 0.02f, 300f), roadMat, phys);

        // Поперечная разметка (только визуальная, без коллайдеров — не мешает разбегу)
        for (int i = 0; i < 10; i++)
        {
            float z = -50f + i * 20f;
            var mark = MakeBox("RunwayMark" + i, null, new Vector3(0f, 0.015f, z), new Vector3(0.5f, 0.02f, 4f), lineMat);
            var mc = mark.GetComponent<Collider>();
            if (mc != null) Object.DestroyImmediate(mc);
        }
        // Боковые линии (без коллайдеров)
        var edgeL = MakeBox("RunwayEdgeL", null, new Vector3(-2.8f, 0.015f, 40f), new Vector3(0.3f, 0.02f, 300f), lineMat);
        var edgeR = MakeBox("RunwayEdgeR", null, new Vector3(2.8f, 0.015f, 40f), new Vector3(0.3f, 0.02f, 300f), lineMat);
        Object.DestroyImmediate(edgeL.GetComponent<Collider>());
        Object.DestroyImmediate(edgeR.GetComponent<Collider>());

        Debug.Log("[Course] Ground built: " + ground.name);
    }

    static GameObject BuildPlane()
    {
        var fuselageMat = MakeMaterial("Fuselage", new Color(0.75f, 0.72f, 0.35f)); // «кукурузный» жёлтый
        var wingMat = MakeMaterial("Wing", new Color(0.82f, 0.78f, 0.4f));
        var darkMat = MakeMaterial("Dark", new Color(0.15f, 0.15f, 0.15f), 0.2f);
        var glassMat = MakeMaterial("Glass", new Color(0.4f, 0.6f, 0.75f), 0.9f);
        var wheelPhys = MakeLowFriction();

        var plane = new GameObject("Plane");
        plane.transform.position = new Vector3(0f, 1.02f, -40f);

        // --- Тело самолёта ---
        var rb = plane.AddComponent<Rigidbody>();
        rb.mass = 500f;                       // 300–600 кг (в практике 500)
        rb.linearDamping = 0.05f;             // 0.02–0.2
        rb.angularDamping = 0.2f;             // 0.02–0.2
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        plane.AddComponent<PlaneBody>();      // центр масс и тензор инерции в Awake

        // Фюзеляж (низкий — чтобы хвост не цеплял землю при отрыве: запас до ~10°)
        MakeBox("Fuselage", plane.transform, Vector3.zero, new Vector3(1f, 1f, 5.4f), fuselageMat);
        // Капот
        MakeBox("Nose", plane.transform, new Vector3(0f, 0.02f, 3.3f), new Vector3(0.8f, 0.85f, 1.2f), fuselageMat);
        // Кабина
        MakeBox("Canopy", plane.transform, new Vector3(0f, 0.63f, 1.1f), new Vector3(0.6f, 0.35f, 1.4f), glassMat);

        // --- Крылья (AeroSurface) ---
        var wingL = MakeBox("WingL", plane.transform, new Vector3(-2.25f, -0.05f, 0.3f), new Vector3(3.5f, 0.14f, 1.6f), wingMat);
        var wingR = MakeBox("WingR", plane.transform, new Vector3(2.25f, -0.05f, 0.3f), new Vector3(3.5f, 0.14f, 1.6f), wingMat);
        // Диэдрал ±5°: поперечная устойчивость (боковое скольжение создаёт восстанавливающий крен)
        wingL.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
        wingR.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);

        // --- Хвостовое оперение ---
        var tailH = MakeBox("TailHorizontal", plane.transform, new Vector3(0f, 0.1f, -2.7f), new Vector3(2.4f, 0.12f, 0.9f), wingMat);
        var fin = MakeBox("TailVertical", plane.transform, new Vector3(0f, 0.75f, -2.8f), new Vector3(1.3f, 0.1f, 0.85f), wingMat);
        fin.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // Колёса: сфера-коллайдер + визуальный цилиндр.
        // Основные колёса — под центром масс (z=0.35), чтобы хвост не «уходил в землю» при отрыве
        BuildWheel(plane.transform, new Vector3(0f, -0.7f, 2.2f), wheelPhys);
        BuildWheel(plane.transform, new Vector3(-0.95f, -0.7f, 0.15f), wheelPhys);
        BuildWheel(plane.transform, new Vector3(0.95f, -0.7f, 0.15f), wheelPhys);

        // Винт (визуальный)
        var prop = new GameObject("Propeller");
        prop.transform.SetParent(plane.transform, false);
        prop.transform.localPosition = new Vector3(0f, 0.02f, 3.95f);
        var propDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        propDisc.name = "PropHub";
        propDisc.transform.SetParent(prop.transform, false);
        propDisc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        propDisc.transform.localScale = new Vector3(0.35f, 0.06f, 0.35f);
        propDisc.GetComponent<Renderer>().sharedMaterial = darkMat;
        for (int i = 0; i < 3; i++)
        {
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade" + i;
            blade.transform.SetParent(prop.transform, false);
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
            blade.transform.localPosition = Vector3.zero;
            blade.transform.localScale = new Vector3(1.7f, 0.18f, 0.05f);
            blade.GetComponent<Renderer>().sharedMaterial = darkMat;
            Object.DestroyImmediate(blade.GetComponent<Collider>());
        }

        // --- Модули ---
        var aeroL = wingL.AddComponent<AeroSurface>();
        ConfigureAero(aeroL, AeroSurface.SurfaceType.Wing, 5.6f, -4f, 6f, false);
        var aeroR = wingR.AddComponent<AeroSurface>();
        ConfigureAero(aeroR, AeroSurface.SurfaceType.Wing, 5.6f, -4f, 6f, false);

        var aeroTail = tailH.AddComponent<AeroSurface>();
        // Наклон стабилизатора (+8°): на крейсерском угле даёт прижимную силу хвоста → трим «носом вверх»
        ConfigureAero(aeroTail, AeroSurface.SurfaceType.HorizontalStabilizer, 2.1f, 8f, 20f, true);

        var aeroFin = fin.AddComponent<AeroSurface>();
        ConfigureAero(aeroFin, AeroSurface.SurfaceType.VerticalFin, 1.2f, 0f, 20f, false);

        var engine = plane.AddComponent<PlaneEngine>();
        var controller = plane.AddComponent<PlaneController>();
        var hud = plane.AddComponent<PlaneHud>();

        // Ссылки модулей (SerializedObject)
        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/Plane.inputactions");
        if (inputAsset != null) SetReference(controller, "actions", inputAsset);
        SetReference(controller, "engine", engine);
        SetReference(controller, "elevator", aeroTail);
        SetReference(controller, "rudder", aeroFin);
        SetReference(controller, "leftWing", aeroL);
        SetReference(controller, "rightWing", aeroR);

        SetReference(hud, "body", rb);
        SetReference(hud, "engine", engine);
        SetReference(hud, "wing", aeroL);

        return plane;
    }

    static void ConfigureAero(AeroSurface s, AeroSurface.SurfaceType type, float area, float zeroLift, float deflection, bool invert)
    {
        s.type = type;
        s.area = area;
        s.zeroLiftAngle = zeroLift;
        s.maxDeflection = deflection;
        s.invertControl = invert;
        s.clSlope = 4.0f;
        s.cd0 = 0.012f;
        s.inducedK = 0.07f;
        s.stallAngle = 15f;
    }

    static void BuildWheel(Transform parent, Vector3 localPos, PhysicsMaterial phys)
    {
        var wheel = new GameObject("Wheel");
        wheel.transform.SetParent(parent, false);
        wheel.transform.localPosition = localPos;

        var sphere = wheel.AddComponent<SphereCollider>();
        sphere.radius = 0.3f;
        sphere.sharedMaterial = phys;

        var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "WheelMesh";
        visual.transform.SetParent(wheel.transform, false);
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        visual.transform.localScale = new Vector3(0.6f, 0.06f, 0.6f);
        visual.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Wheel", new Color(0.1f, 0.1f, 0.1f), 0.1f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
    }

    static void BuildCamera(Transform target)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        go.transform.position = new Vector3(0f, 5f, -54f);

        var follow = go.AddComponent<CameraFollow>();
        follow.target = target;
        follow.offset = new Vector3(0f, 4f, -12f);
    }

    static void SetReference(Component component, string field, Object value)
    {
        var so = new SerializedObject(component);
        var prop = so.FindProperty(field);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[Course] Field not found: " + component.GetType().Name + "." + field);
        }
    }
}
