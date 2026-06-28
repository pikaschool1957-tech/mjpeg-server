using System.Net;
using System.Text;
using SkiaSharp;



int totalFrames = 500;
int currentFrame = 0;

HttpListener server = new HttpListener();
string HtmlPage = File.ReadAllText("wwwroot/index.html");

// On Linux you may need to run with sudo or adjust permissions for http://*:8080/
server.Prefixes.Add("http://*:8080/");
server.Start();

Console.WriteLine("Server running on http://localhost:8080");

while (true)
{
    var ctx = server.GetContext();
    _ = Task.Run(() => Handle(ctx));
}

async Task Handle(HttpListenerContext ctx)
{
    string path = ctx.Request.Url.AbsolutePath.ToLower();

    if (path == "/" || path == "/index.html")
        await ServeHtml(ctx);
    else if (path == "/status")
        await ServeStatus(ctx);
    else if (path == "/stream.mjpg")
        await ServeMjpeg(ctx);
    else
    {
        ctx.Response.StatusCode = 404;
        ctx.Response.Close();
    }
}

async Task ServeHtml(HttpListenerContext ctx)
{
    byte[] data = Encoding.UTF8.GetBytes(HtmlPage);
    ctx.Response.ContentType = "text/html";
    ctx.Response.ContentLength64 = data.Length;
    await ctx.Response.OutputStream.WriteAsync(data, 0, data.Length);
    ctx.Response.Close();
}

async Task ServeStatus(HttpListenerContext ctx)
{
    string json = $"{{\"currentFrame\":{currentFrame},\"totalFrames\":{totalFrames}}}";
    byte[] data = Encoding.UTF8.GetBytes(json);
    ctx.Response.ContentType = "application/json";
    await ctx.Response.OutputStream.WriteAsync(data, 0, data.Length);
    ctx.Response.Close();
}

async Task ServeMjpeg(HttpListenerContext ctx)
{
    int min = 0;
    int max = 255;
    int skip = 1;

    int.TryParse(ctx.Request.QueryString["min"], out min);
    int.TryParse(ctx.Request.QueryString["max"], out max);
    int.TryParse(ctx.Request.QueryString["skip"], out skip);

    if (skip < 1) skip = 1;
    if (skip > 20) skip = 20;

    ctx.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
    ctx.Response.SendChunked = true;

    currentFrame = 0;

    while (currentFrame < totalFrames && ctx.Response.OutputStream.CanWrite)
    {
        currentFrame += skip;
        if (currentFrame > totalFrames) currentFrame = totalFrames;

        byte[] jpeg = GenerateFrame(currentFrame, min, max);

        string header =
            $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n";

        byte[] headerBytes = Encoding.ASCII.GetBytes(header);

        await ctx.Response.OutputStream.WriteAsync(headerBytes, 0, headerBytes.Length);
        await ctx.Response.OutputStream.WriteAsync(jpeg, 0, jpeg.Length);
        await ctx.Response.OutputStream.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), 0, 2);
        await ctx.Response.OutputStream.FlushAsync();

        await Task.Delay(50);
    }

    ctx.Response.Close();
}

byte[] GenerateFrame(int frameIndex, int minIntensity, int maxIntensity)
{
    int width = 320;
    int height = 240;

    using var surface = SKSurface.Create(new SKImageInfo(width, height));
    var canvas = surface.Canvas;

    float t = (float)frameIndex / totalFrames;
    int intensity = minIntensity + (int)((maxIntensity - minIntensity) * t);
    if (intensity < 0) intensity = 0;
    if (intensity > 255) intensity = 255;

    var color = new SKColor(
        (byte)intensity,
        (byte)(255 - intensity),
        (byte)((intensity * 2) % 255)
    );

    canvas.Clear(color);

    using var font = new SKFont(SKTypeface.Default, 32);
    using var paint = new SKPaint
    {
        Color = SKColors.White,
        IsAntialias = true
    };
    using var blob = SKTextBlob.Create($"Frame {frameIndex}", font);

    canvas.DrawText(blob, 10, 40, paint);

    using var image = surface.Snapshot();
    using var data = image.Encode(SKEncodedImageFormat.Jpeg, 80);

    return data.ToArray();
}

