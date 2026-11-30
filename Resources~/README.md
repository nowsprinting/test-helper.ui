# Pictogram Sources

Covers the PNG files in this folder: what they are the sources of, their image format, and how to regenerate the embedded data after editing one.

Out of scope:

- How the pictograms are shown — see [DefaultDebugVisualizer.cs](../Runtime/Visualizers/DefaultDebugVisualizer.cs)

## Files

The PNG files are the sources of the built-in pictograms of `DefaultDebugVisualizer`.
Unity does not import this folder, because its name ends with `~`.
Each file is embedded as a base64 string constant in [EmbeddedPictograms.cs](../Runtime/Visualizers/EmbeddedPictograms.cs), so the pictograms are built into a player only when the `TestHelper.UI` assembly is.

| File             | Constant                       |
|------------------|--------------------------------|
| `eye.png`        | `EmbeddedPictograms.Eye`       |
| `eye_slash.png`  | `EmbeddedPictograms.EyeSlash`  |
| `hand_slash.png` | `EmbeddedPictograms.HandSlash` |
| `lock.png`       | `EmbeddedPictograms.Lock`      |
| `ripple.png`     | `EmbeddedPictograms.Ripple`    |

## Image Format

Each image is a 64x64 pixel PNG file with an alpha channel.
The visualizer loads the image as it is, and multiplies it by the color of the indicator.
Give the transparent pixels around the glyph the color of the glyph, so that bilinear filtering does not darken its edges.

## Regenerating a Constant

After editing an image, run the following command at the package root, replacing `eye.png` with the edited file:

```bash
base64 < Resources~/eye.png | tr -d '\n'
```

Replace the value of the corresponding constant with the output.
The `EmbeddedPictogramsTest` class fails while a constant differs from its PNG file.
