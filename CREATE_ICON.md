# Creating an App Icon for FlowVoice

## Quick Method: Use Online Icon Generator

1. Go to https://www.favicon-generator.org/ or https://redketchup.io/icon-editor
2. Design a simple icon:
   - Microphone symbol
   - Voice wave
   - "FV" letters
   - Use blue/green colors
3. Export as `.ico` format (256x256, 128x128, 64x64, 48x48, 32x32, 16x16)
4. Save as `app.ico` in `src/FlowVoice.App/`
5. Rebuild project

## Using PowerShell (Quick PNG to ICO conversion)

If you have a 256x256 PNG:

```powershell
# Install ImageMagick or use online converter
# Or use Windows built-in:

Add-Type -AssemblyName System.Drawing
$png = [System.Drawing.Image]::FromFile("icon.png")
$icon = [System.Drawing.Icon]::FromHandle($png.GetHicon())
$stream = [System.IO.File]::Create("app.ico")
$icon.Save($stream)
$stream.Close()
```

## Current Status

The app will build without an icon (ApplicationIcon property removed from .csproj).
Once you have `app.ico`, re-enable it in `FlowVoice.App.csproj`:

```xml
<ApplicationIcon>app.ico</ApplicationIcon>
```

Then rebuild.
