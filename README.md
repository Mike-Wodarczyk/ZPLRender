# ZPLRender

ZPLRender is a .NET library for rendering a supported subset of Zebra Programming Language (ZPL) label formats into monochrome bitmaps. It also includes a compact bitmap library and utilities for working with Zebra font files.

## Features

- Render ZPL to a monochrome bitmap with a caller-selected width and height.
- Render text using bundled Zebra fonts and TrueType font helpers.
- Set default text fonts and dimensions with `^CF`; fonts 1–9 fall back to font 0 at a height of 12 dots.
- Draw graphic primitives and inline/downloaded graphics.
- Render Code 128, UPC-A, EAN-13, Interleaved 2 of 5, QR Code, and Data Matrix barcodes.
- Read and write bitmap images, save BMP or PNG files, and manipulate pixels with `MonoBitmap`.

ZPLRender implements selected ZPL commands; it is not intended to be a complete Zebra printer emulator. Check rendering errors for each input and verify output for your label requirements.

## Requirements

- .NET SDK capable of targeting `net11.0`.
- Windows for the `ZebraFntReader` and `ZebraFontBuilder` tools, which target `net11.0-windows`.

## Quick start

Reference `ZPLRender/ZPLRender.csproj` from your application, then render a ZPL string:

```csharp
using ZPLRender;

var renderer = new ZPL2Bitmap();
const string zpl = """
	^XA
	^FO30,30
	^A0N,40,30
	^FDHello, label!^FS
	^XZ
	""";

var bitmap = renderer.Render(zpl, width: 400, height: 200);

if (renderer.AnyErrors)
{
	foreach (string error in renderer.Errors)
	{
		Console.Error.WriteLine(error);
	}
}
else
{
	bitmap.SavePng("label.png");
}
```

`Render` returns a `MonochromeBitmap.MonoBitmap`. Use `SavePng` or `Save` to write the result as PNG or BMP, respectively. `AnyErrors` and `Errors` report commands the renderer could not process.

## Build and test

From the repository root:

```powershell
dotnet build ZPLRender.slnx
dotnet test ZPLRender.slnx
```

## Solution layout

- `ZPLRender/` — ZPL parsing and rendering library, including bundled font resources.
- `MonochromeBitmap/` — monochrome bitmap type and image operations.
- `ZPLRender.Test/` — renderer tests and sample assets.
- `MonochromeBitmap.Test/` — bitmap library tests.
- `Fonts/` — font-related assets.
- `Tools/ZebraFntReader/` — reads Zebra `.FNT` files and converts between `.FNT` and JSON.
- `Tools/ZebraFontBuilder/` — Windows utility for creating Zebra font resources from image assets.

### ZebraFntReader examples

Run the tool with an input `.FNT` file to print a human-readable description, or use its conversion modes:

```powershell
dotnet run --project Tools\ZebraFntReader\ZebraFntReader.csproj -- tojson input.fnt output.json
dotnet run --project Tools\ZebraFntReader\ZebraFntReader.csproj -- fromjson input.json output.fnt
dotnet run --project Tools\ZebraFntReader\ZebraFntReader.csproj -- input.fnt
```
