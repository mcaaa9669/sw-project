using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSection17LeverMigration
{
    static readonly string Result = Path.GetFullPath("ArtPreviews/Stage01Fixes/Section17LeverMigration.txt");
    static CodexSection17LeverMigration() { EditorApplication.delayCall += Apply; }
    static void Apply()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Apply; return; }
        try
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/Stages/Stage01.unity");
            Check(scene.IsValid() && scene.isLoaded, "Open Stage01 scene is required to preserve the user's newly placed lever");
            GameObject section = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name.TrimEnd('.') == "1-7") section = root;
            Check(section != null,"1-7 section not found");
            WeightButton button = null;
            foreach(var candidate in section.GetComponentsInChildren<WeightButton>(true))
            {
                if(candidate.onPressed == null) continue;
                for(int i=0;i<candidate.onPressed.GetPersistentEventCount();i++)
                    if(candidate.onPressed.GetPersistentTarget(i) is GameObject target && target.name == "Moving Floor 1-7")
                    { Check(button == null || button == candidate,"Multiple platform buttons found"); button=candidate; }
            }
            Check(button != null,"Original 1-7 platform button not found");
            Lever lever = null;
            foreach(var root in scene.GetRootGameObjects())
            foreach(var candidate in root.GetComponentsInChildren<Lever>(true))
            {
                if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(candidate.gameObject) !=
                    "Assets/Prefabs/Gimmicks/Lever_Stage01_Spirit.prefab") continue;
                if(!candidate.transform.IsChildOf(section.transform) &&
                    Mathf.Abs(candidate.transform.position.x-section.transform.position.x)>18f) continue;
                Check(lever == null,"Multiple new spirit levers near 1-7; cannot choose safely"); lever=candidate;
            }
            Check(lever != null,"New Stage01 spirit lever was not found in the open scene");
            var source = new SerializedObject(button);
            var calls = source.FindProperty("onPressed.m_PersistentCalls.m_Calls");
            var targets = new List<GameObject>();
            for(int i=0;i<calls.arraySize;i++)
            {
                var call=calls.GetArrayElementAtIndex(i);
                Check(call.FindPropertyRelative("m_MethodName").stringValue=="SetActive" &&
                    call.FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue,
                    "Button has a non-activation action; requires explicit mapping");
                var target=call.FindPropertyRelative("m_Target").objectReferenceValue as GameObject;
                Check(target!=null,"Button target missing"); targets.Add(target);
            }
            Check(targets.Count>0,"No button platform targets");
            Undo.RecordObject(lever,"Move 1-7 platform activation to spirit lever");
            foreach(var target in targets)
            {
                bool exists=false;
                for(int i=0;i<lever.onActivated.GetPersistentEventCount();i++)
                    exists |= lever.onActivated.GetPersistentTarget(i)==target &&
                        lever.onActivated.GetPersistentMethodName(i)=="SetActive";
                if(!exists)UnityEventTools.AddBoolPersistentListener(lever.onActivated,target.SetActive,true);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(lever);
            EditorUtility.SetDirty(lever);
            var migrated=new SerializedObject(lever).FindProperty("onActivated.m_PersistentCalls.m_Calls");
            foreach(var target in targets)
            {
                bool valid=false;
                for(int i=0;i<migrated.arraySize;i++)
                {
                    var call=migrated.GetArrayElementAtIndex(i);
                    valid |= call.FindPropertyRelative("m_Target").objectReferenceValue==target &&
                        call.FindPropertyRelative("m_MethodName").stringValue=="SetActive" &&
                        call.FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue;
                }
                Check(valid,"Lever activation target not serialized correctly");
            }
            var oldRoot=PrefabUtility.GetOutermostPrefabInstanceRoot(button.gameObject);
            if(oldRoot==null)oldRoot=button.gameObject;
            Check(oldRoot!=section && !lever.transform.IsChildOf(oldRoot.transform),"Unsafe button deletion target");
            string removed=oldRoot.name;
            Undo.DestroyObjectImmediate(oldRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            Check(EditorSceneManager.SaveScene(scene),"Scene save failed");
            File.WriteAllText(Result,"PASS: migrated "+targets.Count+" existing platform activation target(s) from 1-7 button to user's newly placed "+lever.name+". Lever ON calls SetActive(true); existing lever position/scale and spirit-only configuration preserved. Removed old button '"+removed+"'. No new OFF action. Stage01 saved. Live interaction not play-tested.");
        }
        catch(Exception e){File.WriteAllText(Result,"FAIL: "+e);}
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
}
