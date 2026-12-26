# LiveText for QuickLook

Copy text from a screenshot without leaving QuickLook.

![Dragging across the message in a sample Windows dialog](assets/readme/window.gif)

Press <kbd>Space</kbd> to preview the screenshot. Drag over the words you want and press <kbd>Ctrl</kbd> + <kbd>C</kbd>. Use <kbd>Ctrl</kbd> + <kbd>A</kbd> for all recognized text.

<sub>Sample Windows dialog captured for this demo. LiveText rendered the selection. The pointer is animated. [Still image](assets/readme/window.png)</sub>

## Compatibility

| | |
|:--|:--|
| QuickLook | 4.6.0 (development and testing baseline) |
| Images | PNG, JPEG, JFIF, BMP, TIFF |
| Languages | English and available Chinese OCR language pack, with a system-language fallback |

Small text, complex backgrounds and unusual layouts can still produce recognition errors.

## Build from source

A ready-to-install `.qlplugin` package has not yet been published.

Requires Windows, .NET SDK 8, the .NET Framework 4.6.2 targeting pack, and `QuickLook.Common.dll` from a compatible QuickLook installation.

```powershell
dotnet build -c Release -p:QuickLookCommonPath="C:\path\to\QuickLook.Common.dll"
```

The plugin was built and tested locally against QuickLook 4.6.0. The repository's portable build configuration has not yet been independently validated.

## 中文

在 QuickLook 中按空格预览图片，直接拖选文字，再按 Ctrl+C 复制。Ctrl+A 可全选识别结果。识别在本地进行，支持英文及已安装的中文 OCR 语言包。目前提供源码，独立安装包尚未发布。

[QuickLook](https://github.com/QL-Win/QuickLook) · [Report an issue](https://github.com/xandri19wang/QuickLook.Plugin.LiveText/issues)

<sub>Independent plugin by <a href="https://github.com/xandri19wang">xandri19wang</a>.</sub>
