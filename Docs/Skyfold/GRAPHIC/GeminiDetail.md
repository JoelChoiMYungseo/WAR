# Gemini surface detail

Close the project in Unity. From the WAR root in PowerShell, install once and run with your own absolute image path.

```powershell
[IO.File]::Copy("$PWD\Art_Source\Skyfold\scripts\SkyfoldGemini.cs", "$PWD\Assets\Editor\SkyfoldGemini.cs", $false)
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.3f1\Editor\Unity.exe'
& $unity -batchmode -quit -projectPath "$PWD" -executeMethod SkyfoldGemini.Run -geminiImage "D:\Art\panel.png" -logFile - | Out-Host
$LASTEXITCODE
```

Repeat the last two lines for each new input. Use opaque square PNG/JPG (256–4096 px, 1024 recommended), seamless fine metal grain without lettering, silhouettes or strong directional features. Broad shading is filtered out. Smart UV islands can rotate or split patterns at seams.

Expect exit code 0 and a Skyfold output log entry under Assets/Art/Skyfold/Gemini_<id>. Each run creates a linear mipmapped Detail.asset and three independent URP/Lit materials. A failed run may leave a partial folder. Only remove that run's unused folder.

skytex.py bevels and unwraps before baking, with smoothness packed into albedo alpha. This tool skips that process. It copies the existing SKY_Fighter_Jet, SKY_Fighter_Hover and SKY_Carrier materials and adds grayscale Detail Albedo on UV0. At scale 0.08 the shader multiplier ranges from 0.92 to 1.08. Carrier uses 2× tiling, fighters 1×. The effect covers painted markings too. Original base, normal, emission and smoothness inputs stay intact.

For a comparison assign each matching clone to a duplicate renderer in place of its SKY material. Check markings, seams, highlights and distant shimmer. Lower Detail Albedo scale if needed. Restore the original material to revert. No prefab or FBX remaps are automated.
