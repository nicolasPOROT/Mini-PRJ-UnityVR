using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

[InitializeOnLoad]
static class MenuAvatarPlacementOnce
{
    const string Menu = "Assets/Scenes/MainMenu.unity";
    const string Play = "Assets/Scenes/PlayScene.unity";
    const string Request = "Temp/MenuAvatarPlacement.request";
    const string Report = "Temp/MenuAvatarPlacement.log";
    const string TestKey = "MenuAvatarPlacement.OneShotTest";
    static int firstFrame;
    static bool simulated;
    static AvatarBodyDriver driver;
    static XROrigin origin;
    static Vector3 calibratedEyeLocal;

    static MenuAvatarPlacementOnce()
    {
        EditorApplication.delayCall += Install;
        EditorApplication.playModeStateChanged += OnPlay;
    }

    static void Log(string text) => File.AppendAllText(Report, text + Environment.NewLine);
    static void Require(bool test, string why) { if (!test) throw new InvalidOperationException(why); }
    static XROrigin GetOrigin(Scene scene) => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<XROrigin>(true)).Single(x=>x.isActiveAndEnabled);
    static GameObject Avatar(Scene scene) => scene.GetRootGameObjects().Single(r=>r.name=="PlayerAvatar");

    static void Install()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        Scene menu = SceneManager.GetSceneByPath(Menu);
        bool opened = !menu.isLoaded;
        try
        {
            bool canShowMenu = Enumerable.Range(0, SceneManager.sceneCount).All(i=>!SceneManager.GetSceneAt(i).isDirty);
            if (opened) menu = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Additive);
            Require(!menu.isDirty,"MainMenu contient des modifications non enregistrées.");
            var xr = GetOrigin(menu);
            var head = xr.Camera.transform;
            var left = head.parent.Find("LeftHand");
            var right = head.parent.Find("RightHand");
            Require(left && right && !left.Find("Target_MainG") && !right.Find("Target_MainD") &&
                !menu.GetRootGameObjects().Any(r=>r.name=="PlayerAvatar"),"Le rig du menu existe déjà ou le tracking est incomplet.");

            var source = EditorSceneManager.OpenPreviewScene(Play);
            try
            {
                var root = Avatar(source);
                var arms = root.GetComponentsInChildren<TwoBoneIKConstraint>();
                Require(arms.Length == 2,"Deux contraintes de bras attendues.");
                var targets = arms.Select(c=>c.data.target).ToArray();
                SceneManager.MoveGameObjectToScene(root, menu);
                for (int i=0; i<arms.Length; i++)
                {
                    var target = targets[i];
                    var hand = target.name=="Target_MainD" ? right : left;
                    Require(target.name=="Target_MainD" || target.name=="Target_MainG","Cible inattendue.");
                    var copy = new GameObject(target.name).transform;
                    SceneManager.MoveGameObjectToScene(copy.gameObject, menu);
                    copy.SetParent(hand, false);
                    copy.SetLocalPositionAndRotation(target.localPosition, target.localRotation);
                    copy.localScale = target.localScale;
                    var data = arms[i].data;
                    data.target = copy;
                    arms[i].data = data;
                    EditorUtility.SetDirty(arms[i]);
                }
                var body = root.GetComponent<AvatarBodyDriver>();
                var refs = new SerializedObject(body);
                refs.FindProperty("head").objectReferenceValue = head;
                refs.FindProperty("floor").objectReferenceValue = xr.Origin.transform;
                refs.FindProperty("leftController").objectReferenceValue = left;
                refs.FindProperty("rightController").objectReferenceValue = right;
                refs.ApplyModifiedPropertiesWithoutUndo();
                root.transform.SetPositionAndRotation(head.position,Quaternion.Euler(0f,AvatarBodyDriver.HeadYaw(head),0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
                EditorSceneManager.MarkSceneDirty(menu);
                CheckBindings(menu);
                Require(EditorSceneManager.SaveScene(menu),"Échec de sauvegarde de MainMenu.");
                Log("Saved. Root="+root.transform.position.ToString("F4")+" Camera="+head.position.ToString("F4")+" Player="+xr.Origin.transform.position.ToString("F4"));
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }

            if (canShowMenu)
            {
                menu=EditorSceneManager.OpenScene(Menu,OpenSceneMode.Single);
                CheckBindings(menu);
                Selection.activeGameObject=Avatar(menu);
                Log("Reopened and checked saved scene.");
                SessionState.SetBool(TestKey,true);
                EditorApplication.delayCall += EditorApplication.EnterPlaymode;
            }
            else
            {
                var saved=EditorSceneManager.OpenPreviewScene(Menu);
                try { CheckBindings(saved); } finally { EditorSceneManager.ClosePreviewScene(saved); }
                if(opened) EditorSceneManager.CloseScene(menu,true);
                Log("Verified saved menu. Other scenes contain unsaved changes; no Play Mode run.");
            }
        }
        catch(Exception ex)
        {
            Log("INSTALL ERROR "+ex);
            if(opened && menu.isLoaded && SceneManager.sceneCount>1) EditorSceneManager.CloseScene(menu,true);
        }
    }

    static void CheckBindings(Scene scene)
    {
        var root=Avatar(scene);
        var xr=GetOrigin(scene);
        var head=xr.Camera.transform;
        var body=root.GetComponent<AvatarBodyDriver>();
        var animator=root.GetComponent<Animator>();
        Require(animator && animator.isHuman && animator.runtimeAnimatorController && root.GetComponent<BoneRenderer>().transforms.Length>=50,"Configuration humanoïde incomplète.");
        Require(root.GetComponent<RigBuilder>().layers.Single().rig.transform.parent==root.transform,"Couche du rig incorrecte.");
        var refs=new SerializedObject(body);
        Require(refs.FindProperty("head").objectReferenceValue==head && refs.FindProperty("floor").objectReferenceValue==xr.Origin.transform,"Références caméra ou sol incorrectes.");
        var arms=root.GetComponentsInChildren<TwoBoneIKConstraint>();
        Require(arms.Length==2,"Deux bras attendus.");
        foreach(var arm in arms)
        {
            var d=arm.data;
            bool right=arm.name=="IK_BrasDroit";
            var hand=head.parent.Find(right ? "RightHand" : "LeftHand");
            Require(refs.FindProperty(right?"rightController":"leftController").objectReferenceValue==hand &&
                d.target==hand.Find(right?"Target_MainD":"Target_MainG") && d.root.IsChildOf(root.transform) && d.mid.IsChildOf(d.root) &&
                d.tip==animator.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand) && d.hint.IsChildOf(arm.transform),"Références IK invalides : "+arm.name);
        }
    }

    static void OnPlay(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(TestKey,false)) return;
        if (state==PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseBool(TestKey);
            Log("Returned to edit mode.");
            return;
        }
        if (state!=PlayModeStateChange.EnteredPlayMode) return;
        try
        {
            var scene=SceneManager.GetActiveScene();
            CheckBindings(scene);
            origin=GetOrigin(scene);
            driver=Avatar(scene).GetComponent<AvatarBodyDriver>();
            var refs=new SerializedObject(driver);
            var model=PrefabUtility.GetCorrespondingObjectFromSource(driver.gameObject);
            var modelAnimator=model.GetComponent<Animator>();
            calibratedEyeLocal=model.transform.InverseTransformPoint(modelAnimator.GetBoneTransform(HumanBodyBones.Head).position)+refs.FindProperty("eyeOffsetFromHeadBone").vector3Value;
            simulated=!InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            if (simulated)
            {
                var head=origin.Camera.transform;
                foreach(var component in origin.GetComponentsInChildren<TrackedPoseDriver>()) component.enabled=false;
                head.SetPositionAndRotation(origin.Origin.transform.position+new Vector3(.1f,1.65f,.1f),Quaternion.Euler(0,30,0));
                head.parent.Find("LeftHand").SetPositionAndRotation(head.TransformPoint(new Vector3(-.24f,-.32f,.31f)),head.rotation);
                head.parent.Find("RightHand").SetPositionAndRotation(head.TransformPoint(new Vector3(.24f,-.32f,.31f)),head.rotation);
                driver.Calibrate();
            }
            firstFrame=Time.frameCount;
            EditorApplication.update+=CheckPose;
        }
        catch(Exception ex) { Log("PLAY ERROR "+ex); EditorApplication.ExitPlaymode(); }
    }

    static void CheckPose()
    {
        if (Time.frameCount-firstFrame<8) return;
        EditorApplication.update-=CheckPose;
        try
        {
            Require(driver.GetComponent<RigBuilder>().graph.IsValid(),"Graphe IK inactif.");
            var head=origin.Camera.transform;
            var eyes=driver.transform.TransformPoint(calibratedEyeLocal);
            float err=Vector3.Distance(eyes,head.position);
            Log("Play synthetic="+simulated+" eye offset error="+err.ToString("F5")+" m");
            Require(err<.002f,"Décalage de calibration inattendu.");
            foreach(var arm in driver.GetComponentsInChildren<TwoBoneIKConstraint>())
            {
                float distance=Vector3.Distance(arm.data.tip.position,arm.data.target.position);
                Log(arm.name+" wrist error="+distance.ToString("F5")+" m");
                if(simulated) Require(distance<.005f,"Poignet hors de la cible.");
            }
            Log("PLAY PASS");
        }
        catch(Exception ex) { Log("PLAY ERROR "+ex); }
        finally { EditorApplication.ExitPlaymode(); }
    }
}
