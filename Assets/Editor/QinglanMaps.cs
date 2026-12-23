using UnityEditor;
public class QinglanMaps : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/QMap")) return;
        var t=(TextureImporter)assetImporter;
        t.maxTextureSize=8192;
        t.mipmapEnabled=true;
        t.sRGBTexture=assetPath.Contains("QMap1.") || assetPath.Contains("QMap3.");
        t.textureCompression=TextureImporterCompression.CompressedHQ;
        t.anisoLevel=4;
        var p=t.GetPlatformTextureSettings("Android");
        p.name="Android"; p.overridden=true; p.maxTextureSize=8192;
        p.format=TextureImporterFormat.ASTC_4x4;
        t.SetPlatformTextureSettings(p);
    }
}
