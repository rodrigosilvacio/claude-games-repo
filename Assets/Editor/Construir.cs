using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Esconde.Editor
{
    /// <summary>Build para o GitHub Pages. Menu: Esconde-Esconde > Gerar versao web.</summary>
    public static class Construir
    {
        const string Cena = "Assets/Cena.unity";

        [MenuItem("Esconde-Esconde/Gerar versao web")]
        public static void WebGL()
        {
            Configurar(); string destino = "build/WebGL/WebGL"; var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-customBuildPath") destino = a[i + 1];
            Directory.CreateDirectory(destino);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Cena }, locationPathName = destino, target = BuildTarget.WebGL, options = BuildOptions.None });
            Debug.Log("Build: " + r.summary.result + ", " + r.summary.totalSize / 1048576 + " MB, erros " + r.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Esconde-Esconde/Preparar projeto")]
        public static void Configurar()
        {
            PlayerSettings.companyName = "Esconde-Esconde"; PlayerSettings.productName = "Esconde-Esconde"; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true; PlayerSettings.stripEngineCode = true; PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            // O GitHub Pages nao envia Content-Encoding: o proprio carregador descompacta.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.nameFilesAsHashes = true; PlayerSettings.WebGL.template = "PROJECT:Esconde";
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            // o jogo usa a classe Input classica: garante que ela esteja ligada
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ent = ps.FindProperty("activeInputHandler");
            if (ent != null && ent.intValue == 1) { ent.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo(); }
            if (!File.Exists(Cena)) EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Cena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Cena, true) }; AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Importacao: normais, rugosidade e luz sao dados lineares, nao cor.</summary>
    public class Texturas : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/")) return;
            var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath);
            bool luz = n.StartsWith("luz_"), amb = n == "ambiente"; t.textureType = TextureImporterType.Default; t.sRGBTexture = !(luz || amb || n.EndsWith("_n") || n.EndsWith("_r"));
            t.mipmapEnabled = !luz; t.anisoLevel = 8; t.filterMode = luz ? FilterMode.Bilinear : FilterMode.Trilinear; t.wrapMode = luz ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.maxTextureSize = luz ? 4096 : 2048; t.textureCompression = luz || amb ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.alphaIsTransparency = n.EndsWith("_opacity");
        }
    }
}
