# mjpeg-server

A tiny MJPEG server written in C# using SkiaSharp to generate frames on the fly.

This repository hosts a minimal HTTP server (Program.cs) that serves:

- a simple HTML page (wwwroot/index.html) at `/` or `/index.html`
- a JSON status endpoint at `/status`
- an MJPEG video stream at `/stream.mjpg`

Requirements
------------

- .NET 6.0 or later (SDK) installed. The project uses top-level statements and the generic host APIs available in modern .NET.
- NuGet package: SkiaSharp. On Linux you may also need the native assets package for SkiaSharp:
  - `SkiaSharp.NativeAssets.Linux` (or the appropriate native assets package for your platform)

Quick setup
-----------

1. Restore dependencies:

   dotnet restore

2. If SkiaSharp is not referenced in the project file, add it:

   dotnet add package SkiaSharp
   dotnet add package SkiaSharp.NativeAssets.Linux  # linux only, optional

3. Build and run:

   dotnet run --project .

The server listens on port 8080 by default. On Linux you may need to run with elevated privileges or configure permissions to bind to `http://*:8080/` (the code uses HttpListener with the prefix http://*:8080/). Example:

   sudo dotnet run --project .

or configure a binding with `netsh`/`httpcfg` equivalent for your platform.

What the server does
--------------------

- The server reads `wwwroot/index.html` on startup and serves it for requests to `/` and `/index.html`.
- The `/status` endpoint returns JSON with the current frame index and total frames, e.g.:

  {"currentFrame":123,"totalFrames":500}

- The `/stream.mjpg` endpoint returns an MJPEG multipart stream (Content-Type: `multipart/x-mixed-replace; boundary=frame`). Frames are generated with SkiaSharp and encoded to JPEG.

Stream query parameters
-----------------------

You can control the stream via query parameters on `/stream.mjpg`:

- `min` — minimum intensity (0-255)
- `max` — maximum intensity (0-255)
- `skip` — how many frames to skip per iteration (controls stepping). Clamped to the range [1, 20].

Example:

- http://localhost:8080/stream.mjpg?min=10&max=200&skip=2

Implementation notes
--------------------

- The total number of frames is set by the `totalFrames` variable in Program.cs (default 500). If you want a continuous stream, edit that variable or change the loop logic.
- The program uses `HttpListener` and returns chunked responses for the MJPEG stream. The code sets `ctx.Response.SendChunked = true` and writes each multipart frame manually.
- Frames are rendered using SkiaSharp with a solid background color and drawn text showing the frame index.
- The generated JPEG quality is set to 80 when encoding.

Development / Troubleshooting
-----------------------------

- If you get runtime errors related to Skia native libraries on Linux, install the appropriate Skia native assets package (see "SkiaSharp.NativeAssets.Linux") or consult SkiaSharp docs for platform-specific prerequisites.
- If binding to `http://*:8080/` fails on your OS, change the prefix in Program.cs to `http://localhost:8080/` for local-only binding, or configure OS-level HTTP reservations.
- To modify the visual output, edit `GenerateFrame` in Program.cs.

License
-------

This repository does not include a license file. Add a LICENSE if you intend to publish or share this code under a specific license.
