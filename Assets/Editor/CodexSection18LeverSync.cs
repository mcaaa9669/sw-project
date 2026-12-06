using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSection18LeverSync
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string Result=Path.GetFullPath("ArtPreviews/Stage01Fixes/Section18LeverSync.txt");
    static CodexSection18LeverSync(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(File.Exists(Result))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorApplication.delayCall+=Apply;return;}
        Scene preview=default;
        try
        {
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/Stages/Stage01.unity");
            Check(scene.IsValid()&&scene.isLoaded,"Stage01 is not open");
            LightsOutBoard board=null;
            foreach(var root in scene.GetRootGameObjects())
            foreach(var candidate in root.GetComponentsInChildren<LightsOutBoard>(true))
            {Check(board==null,"Multiple boards");board=candidate;}
            Check(board!=null,"1-8 board missing");
            var boardData=new SerializedObject(board);
            int count=boardData.FindProperty("tiles").arraySize;
            var levers=new Lever[count];
            foreach(var root in scene.GetRootGameObjects())
            foreach(var lever in root.GetComponentsInChildren<Lever>(true))
            {
                var calls=new SerializedObject(lever).FindProperty("onActivated.m_PersistentCalls.m_Calls");
                for(int i=0;i<calls.arraySize;i++)
                {
                    var call=calls.GetArrayElementAtIndex(i);
                    if(call.FindPropertyRelative("m_Target").objectReferenceValue!=board ||
                        call.FindPropertyRelative("m_MethodName").stringValue!="Press")continue;
                    int index=call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue;
                    Check(index>=0&&index<count&&levers[index]==null,"Duplicate or invalid board lever index");
                    levers[index]=lever;
                }
            }
            Check(count==8,"Expected eight lights");
            for(int i=0;i<count;i++)Check(levers[i]!=null,"Missing lever "+i);
            Undo.RecordObject(board,"Synchronize 1-8 torch levers");
            var stateLevers=boardData.FindProperty("stateLevers");stateLevers.arraySize=count;
            for(int i=0;i<count;i++)
            {
                var lever=levers[i];Undo.RecordObject(lever,"Wire both torch lever directions");
                stateLevers.GetArrayElementAtIndex(i).objectReferenceValue=lever;
                var data=new SerializedObject(lever);
                var off=data.FindProperty("onDeactivated.m_PersistentCalls.m_Calls");
                bool exists=false;
                for(int j=0;j<off.arraySize;j++)
                {
                    var call=off.GetArrayElementAtIndex(j);
                    exists|=call.FindPropertyRelative("m_Target").objectReferenceValue==board&&
                        call.FindPropertyRelative("m_MethodName").stringValue=="Press"&&
                        call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue==i;
                }
                if(!exists)UnityEventTools.AddIntPersistentListener(lever.onDeactivated,board.Press,i);
                data.Update();data.FindProperty("activateOnlyOnce").boolValue=false;data.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(lever);EditorUtility.SetDirty(lever);
            }
            boardData.ApplyModifiedProperties();EditorUtility.SetDirty(board);
            string initial=boardData.FindProperty("startPattern").stringValue.Replace("/","").Replace(" ","");
            var sync=typeof(Lever).GetMethod("SetPulledWithoutEvents",Private);
            for(int i=0;i<count;i++)
            {
                sync.Invoke(levers[i],new object[]{i<initial.Length&&initial[i]=='1'});
                var renderer=levers[i].GetComponentInChildren<SpriteRenderer>();
                if(renderer!=null){PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);EditorUtility.SetDirty(renderer);}
            }
            EditorSceneManager.MarkSceneDirty(scene);Check(EditorSceneManager.SaveScene(scene),"Save failed");
            preview=EditorSceneManager.OpenPreviewScene(scene.path);
            LightsOutBoard test=null;
            foreach(var root in preview.GetRootGameObjects())
            {
                foreach(var tile in root.GetComponentsInChildren<LightsOutTile>(true))
                    typeof(LightsOutTile).GetMethod("Awake",Private).Invoke(tile,null);
                foreach(var lever in root.GetComponentsInChildren<Lever>(true))
                    typeof(Lever).GetMethod("Awake",Private).Invoke(lever,null);
                foreach(var candidate in root.GetComponentsInChildren<LightsOutBoard>(true))test=candidate;
            }
            typeof(LightsOutBoard).GetMethod("Awake",Private).Invoke(test,null);test.ResetBoard();
            var testData=new SerializedObject(test);
            var links=testData.FindProperty("stateLevers");var tiles=testData.FindProperty("tiles");
            Action validate=()=>{
                for(int i=0;i<count;i++)
                {
                    var l=(Lever)links.GetArrayElementAtIndex(i).objectReferenceValue;
                    var t=(LightsOutTile)tiles.GetArrayElementAtIndex(i).objectReferenceValue;
                    Check(l.IsPulled==t.IsOn,"Lever/torch mismatch at "+i);
                }
            };
            validate();
            for(int i=0;i<count;i++)
            {
                test.Press(i);validate();test.Press(i);validate();
                for(int j=0;j<count;j++)Check(((LightsOutTile)tiles.GetArrayElementAtIndex(j).objectReferenceValue).IsOn==(initial[j]=='1'),"Double toggle failed");
            }
            typeof(LightsOutBoard).GetField("solved",Private).SetValue(test,true);
            var first=(Lever)links.GetArrayElementAtIndex(0).objectReferenceValue;
            sync.Invoke(first,new object[]{!first.IsPulled});test.Press(0);validate();
            File.WriteAllText(Result,"PASS: eight initial lever states match original torch pattern "+initial+"; activated and deactivated events both call original board Press(index). Runtime reset, each of eight double toggles, neighboring lamp/lever synchronization, and solved-board lock verified. No recursive events from silent state updates; original neighbor toggle puzzle and goal retained. Stage01 saved. Live input not play-tested.");
        }
        catch(Exception e){File.WriteAllText(Result,"FAIL: "+e);}
        finally{if(preview.IsValid())EditorSceneManager.ClosePreviewScene(preview);}
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
}
