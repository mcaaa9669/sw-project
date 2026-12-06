using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSection17LeverFireLink
{
    static readonly string Result=Path.GetFullPath("ArtPreviews/Stage01Fixes/Section17LeverFireLink.txt");
    static CodexSection17LeverFireLink(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(File.Exists(Result))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorApplication.delayCall+=Apply;return;}
        try
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/Stages/Stage01.unity");
            if(!scene.IsValid()||!scene.isLoaded)throw new Exception("Stage01 not open");
            GameObject section=null;
            foreach(var root in scene.GetRootGameObjects())if(root.name.TrimEnd('.')=="1-7")section=root;
            if(section==null)throw new Exception("1-7 section missing");
            Lever lever=null; GameObject fire=null;
            foreach(var candidate in section.GetComponentsInChildren<Lever>(true))
                if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(candidate.gameObject)=="Assets/Prefabs/Gimmicks/Lever_Stage01_Spirit.prefab")
                {if(lever!=null)throw new Exception("Multiple spirit levers");lever=candidate;}
            foreach(var candidate in section.GetComponentsInChildren<Transform>(true))
                if(candidate.GetComponent<Hazard>()!=null&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(candidate.gameObject)=="Assets/Prefabs/Gimmicks/fire/fire.prefab")
                {if(fire!=null)throw new Exception("Multiple fire targets");fire=candidate.gameObject;}
            if(lever==null||fire==null)throw new Exception("Spirit lever or fire missing");
            Undo.RecordObject(lever,"Hide 1-7 fire when spirit lever activates");
            var data=new SerializedObject(lever);
            var calls=data.FindProperty("onActivated.m_PersistentCalls.m_Calls");
            bool exists=false; bool platforms=false;
            for(int i=0;i<calls.arraySize;i++)
            {
                var c=calls.GetArrayElementAtIndex(i);
                if(c.FindPropertyRelative("m_MethodName").stringValue!="SetActive")continue;
                var target=c.FindPropertyRelative("m_Target").objectReferenceValue as GameObject;
                bool enabled=c.FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue;
                exists|=target==fire&&!enabled;
                platforms|=target!=null&&target.name=="Moving Floor 1-7"&&enabled;
            }
            if(!platforms)throw new Exception("Existing platform activation missing");
            if(!exists)UnityEventTools.AddBoolPersistentListener(lever.onActivated,fire.SetActive,false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(lever);
            EditorUtility.SetDirty(lever);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed");
            File.WriteAllText(Result,"PASS: 1-7 spirit lever ON retains Moving Floor 1-7 SetActive(true) and additionally calls "+fire.name+" SetActive(false). Entire fire object hidden including flame renderer and lethal collider. No OFF action added. Stage01 saved.");
        }
        catch(Exception e){File.WriteAllText(Result,"FAIL: "+e);}
    }
}
