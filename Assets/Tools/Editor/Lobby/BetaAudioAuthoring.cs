using System;
using System.IO;
using System.Linq;
using GundamGame;
using UnityEditor;
using UnityEngine;

namespace GundamLobby.Editor
{
    public static class BetaAudioAuthoring
    {
        [Serializable] sealed class Manifest {public Item[] clips;}
        [Serializable] sealed class Item {public string id,path,group;public bool loop;}
        [MenuItem("Gundam/Beta/M6 Import Original Audio Bank")]
        public static void Apply()
        {
            AssetDatabase.Refresh();
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Game/Resources/AudioBank/manifest.json"));
            var catalog=AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Game/Resources/AudioCatalog.asset");
            if(!catalog){catalog=ScriptableObject.CreateInstance<AudioCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/Game/Resources/AudioCatalog.asset");}
            catalog.clips=manifest.clips.Select(item=>
            {
                string path="Assets/Game/Resources/"+item.path+".wav";
                if(AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    var settings=importer.defaultSampleSettings;
                    settings.loadType=item.group=="BGM"||item.group=="Ambience"?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat=item.id=="ui/hover"?AudioCompressionFormat.PCM:AudioCompressionFormat.Vorbis;settings.quality=.8f;
                    // Mono normalization would undo the deliberately quiet hover envelope.
                    importer.defaultSampleSettings=settings;importer.forceToMono=item.group=="UI"&&item.id!="ui/hover";importer.SaveAndReimport();
                }
                return new AudioCatalog.Entry{id=item.id,group=item.group,loop=item.loop,clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path)};
            }).ToArray();
            if(catalog.clips.Any(c=>!c.clip))throw new InvalidOperationException("Audio bank has missing clips.");
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Reports/Beta");File.WriteAllText("Docs/Reports/Beta/M6_AudioCatalog.txt",catalog.clips.Length+" original DSP audio clips imported. Mixer routing must be verified separately.\n");
        }
    }
}
