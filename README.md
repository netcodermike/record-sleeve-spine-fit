# Record Sleeve Spine Fit

Compare sleeve insert dimensions and detect when spine, flap, or bleed settings exceed a flat board size.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

## Measure the blank

This calculator models a one-piece sleeve with two equal rectangular
panels on either side of a spine. A side closure flap lies opposite the
spine and optional flaps extend from the top and bottom of the back panel.
Enter every dimension in millimeters. Zero removes an optional flap or
spine. The bleed allowance extends around the trim bounds. An optional
stock edge margin reduces the usable board size on every side.

Use the two orientation results to see whether the artwork bounds fit
as cut or with the layout rotated a quarter turn. Each result includes
the amount that exceeds the usable stock dimensions. Layer positions
use the upper-left corner of the unrotated artwork as the origin. Use a
folded test blank to confirm the sleeve's allowances and material behavior.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.
