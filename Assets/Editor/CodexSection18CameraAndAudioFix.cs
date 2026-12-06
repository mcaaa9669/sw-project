using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSection18CameraAndAudioFix
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string Result=Path.GetFullPath("ArtPreviews/Stage01Fixes/Section18CameraAndAudioFix.txt");
    static CodexSection18CameraAndAudioFix(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(File.Exists(Result))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorApplication.delayCall+=Apply;return;}
        Scene preview=default;
        try
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/Stages/Stage01.unity");
            Check(scene.IsValid()&&scene.isLoaded,"Stage01 must be open");
            StageViewController controller=null;GameObject barrier=null;
            foreach(var root in scene.GetRootGameObjects())
            {
                if(root.GetComponentInChildren<StageViewController>(true) is StageViewController c)controller=c;
                if(root.name=="Left Exit Barrier - 1-8")barrier=root;
            }
            Check(controller!=null,"Camera controller missing");
            var views=(StageViewController.View[])typeof(StageViewController).GetField("views",Private).GetValue(controller);
            int index=Array.FindIndex(views,v=>v.name=="1-8");Check(index>=0,"1-8 view missing");
            var view=views[index];var checkpoint=view.saveEntry;
            Check(checkpoint!=null,"1-7 exit / 1-8 entry checkpoint missing");
            Undo.RecordObject(controller,"Fix 1-8 framing");
            view.cameraMode=StageViewController.ViewMode.Fixed;
            view.cameraCenter=controller.transform.parent.TransformPoint(new Vector3(90.65f,9.62f,0));
            view.orthographicSize=8f;view.followBelowHeight=false;view.followAtOrAboveHeight=false;
            view.shiftCameraAtPlayerX=false;view.useHeightCameraCenter=false;
            if(barrier==null)
            {
                barrier=new GameObject("Left Exit Barrier - 1-8");SceneManager.MoveGameObjectToScene(barrier,scene);
                Undo.RegisterCreatedObjectUndo(barrier,"Create 1-8 left boundary");
            }
            int layer=LayerMask.NameToLayer("Ground");barrier.layer=layer>=0?layer:3;
            barrier.transform.position=new Vector3(view.cameraCenter.x-8f*(16f/9f)-.5f,view.cameraCenter.y,0);
            var box=barrier.GetComponent<BoxCollider2D>();if(box==null)box=Undo.AddComponent<BoxCollider2D>(barrier);
            box.size=new Vector2(1,200);box.offset=Vector2.zero;box.isTrigger=false;box.enabled=false;
            view.leftExitBarrier=box;view.tightenLeftExitBarrierAfterEntry=true;
            var trigger=checkpoint.GetComponent<StageViewTrigger>();
            if(trigger==null)trigger=Undo.AddComponent<StageViewTrigger>(checkpoint.gameObject);
            var data=new SerializedObject(trigger);
            data.FindProperty("stageView").objectReferenceValue=controller;
            data.FindProperty("viewIndex").intValue=index;
            data.FindProperty("oneShot").boolValue=true;
            data.FindProperty("introFallCheckpoint").objectReferenceValue=null;
            data.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);EditorUtility.SetDirty(trigger);
            EditorUtility.SetDirty(controller);EditorSceneManager.MarkSceneDirty(scene);
            Check(EditorSceneManager.SaveScene(scene),"Scene save failed");
            preview=EditorSceneManager.OpenPreviewScene(scene.path);
            StageViewController imported=null;
            foreach(var root in preview.GetRootGameObjects())
                if(root.GetComponentInChildren<StageViewController>(true) is StageViewController c)imported=c;
            var importedViews=(StageViewController.View[])typeof(StageViewController).GetField("views",Private).GetValue(imported);
            var importedView=importedViews[index];
            Check(Vector2.Distance(importedView.cameraCenter,new Vector2(138.35f,11.72f))<.001f&&importedView.orthographicSize==8f,"Imported 1-8 framing incorrect");
            Check(importedView.cameraMode==StageViewController.ViewMode.Fixed&&!importedView.followAtOrAboveHeight&&!importedView.followBelowHeight,"1-8 camera is not fixed");
            var importedTrigger=importedView.saveEntry.GetComponent<StageViewTrigger>();
            var td=new SerializedObject(importedTrigger);
            Check(td.FindProperty("viewIndex").intValue==index&&td.FindProperty("stageView").objectReferenceValue==imported,"Checkpoint transition missing");
            Check(importedView.leftExitBarrier!=null&&!importedView.leftExitBarrier.isTrigger&&!importedView.leftExitBarrier.enabled&&importedView.leftExitBarrier.size.y==200,"1-8 boundary incorrect");
            VerifySilentState(preview);
            File.WriteAllText(Result,"PASS: startup silent lever synchronization updates audio watcher baseline, while genuine interaction stays detectable. Imported Stage01 1-7 exit checkpoint switches to 1-8 view index "+index+". Camera fixed at screenshot local (90.65,9.62) -> world (138.35,11.72), size8; dedicated solid 200-high left boundary activates on entry. Stage01 saved. Live play not tested.");
        }
        catch(Exception e){File.WriteAllText(Result,"FAIL: "+e);}
        finally{if(preview.IsValid())EditorSceneManager.ClosePreviewScene(preview);}
    }
    static void VerifySilentState(Scene preview)
    {
        var host=new GameObject("Inactive audio regression host");host.SetActive(false);SceneManager.MoveGameObjectToScene(host,preview);
        var watcher=host.AddComponent<SHELLSFX5AutoWiring>();
        var singleton=typeof(SHELLSFX5AutoWiring).GetField("instance",BindingFlags.Static|BindingFlags.NonPublic);
        var previous=singleton.GetValue(null);
        try
        {
            singleton.SetValue(null,watcher);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gimmicks/Lever_Stage01.prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,preview);var lever=go.GetComponent<Lever>();
            typeof(Lever).GetMethod("Awake",Private).Invoke(lever,null);
            var states=(Dictionary<Lever,bool>)typeof(SHELLSFX5AutoWiring).GetField("leverStates",Private).GetValue(watcher);
            states[lever]=false;
            var silent=typeof(Lever).GetMethod("SetPulledWithoutEvents",Private);
            silent.Invoke(lever,new object[]{true});Check(states[lever]&&lever.IsPulled,"Initial ON caused a false audio transition");
            silent.Invoke(lever,new object[]{false});Check(!states[lever]&&!lever.IsPulled,"Silent OFF baseline mismatch");
            // A genuine pull sets state before board refresh. Same-state refresh must not hide it from the watcher.
            typeof(Lever).GetField("<IsPulled>k__BackingField",Private).SetValue(lever,true);
            silent.Invoke(lever,new object[]{true});Check(!states[lever]&&lever.IsPulled,"Real pull would incorrectly be muted");
        }
        finally{singleton.SetValue(null,previous);}
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
}
