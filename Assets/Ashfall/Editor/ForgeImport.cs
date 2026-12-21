using UnityEditor;
using UnityEngine;
namespace AshfallSurvivors.Editor
{
    public sealed class ForgeImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/Ashfall/Forge/"))return;
            var tex=(TextureImporter)assetImporter;
            bool world=assetPath.EndsWith("stone.jpg");
            tex.mipmapEnabled=world;tex.npotScale=TextureImporterNPOTScale.None;
            tex.wrapMode=TextureWrapMode.Clamp;tex.alphaIsTransparency=!world;
            tex.maxTextureSize=2048;tex.isReadable=false;
            var mobile=tex.GetPlatformTextureSettings("Android");
            mobile.name="Android";mobile.overridden=true;
            mobile.maxTextureSize=world?2048:1024;
            mobile.format=assetPath.EndsWith(".jpg")?TextureImporterFormat.ETC2_RGB4:TextureImporterFormat.ETC2_RGBA8;
            tex.SetPlatformTextureSettings(mobile);
        }
    }
}
