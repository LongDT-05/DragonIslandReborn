# Deterministic chroma-key extraction & eyelid overlay generator for FIRE-RIG-001
# Provenance: Extracts modular RGBA parts from Tools/ArtSources/FireDragon/Generated/*.jpg
# into Assets/Art/Dragons/Fire/Textures/{Adult,Baby}/*.png with lossless spill suppression.

$ErrorActionPreference = 'Stop'

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class FireDragonPartExtractor
{
    public static string ExtractRegion(
        string sourcePath,
        int x0, int y0, int w, int h,
        bool flipX,
        int pad,
        string outputPath)
    {
        using (var src = new Bitmap(sourcePath))
        {
            int mx0 = Math.Max(0, x0);
            int my0 = Math.Max(0, y0);
            int mw = Math.Min(src.Width - mx0, w);
            int mh = Math.Min(src.Height - my0, h);

            using (var cell = new Bitmap(mw, mh, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(cell))
                {
                    g.DrawImage(src, new Rectangle(0, 0, mw, mh), new Rectangle(mx0, my0, mw, mh), GraphicsUnit.Pixel);
                }

                var rect = new Rectangle(0, 0, mw, mh);
                var data = cell.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buf = new byte[stride * mh];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                // Step 1: Chroma green keying + green spill suppression
                // Fire dragon palette (crimson, red, orange, yellow, ivory, dark brown/black)
                // is mathematically orthogonal to pure green (G >> max(R, B)).
                byte[] solidMask = new byte[mw * mh];
                for (int y = 0; y < mh; y++)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < mw; x++)
                    {
                        int idx = rowOff + x * 4;
                        float b = buf[idx + 0] / 255f;
                        float g = buf[idx + 1] / 255f;
                        float r = buf[idx + 2] / 255f;

                        float maxRB = Math.Max(r, b);
                        float greenExcess = g - maxRB;

                        float alpha;
                        if (greenExcess <= 0.045f)
                        {
                            alpha = 1f;
                        }
                        else if (greenExcess >= 0.42f)
                        {
                            alpha = 0f;
                        }
                        else
                        {
                            float t = (greenExcess - 0.045f) / (0.42f - 0.045f);
                            alpha = 1f - t * t * (3f - 2f * t); // smoothstep
                        }

                        if (alpha <= 0.01f)
                        {
                            buf[idx + 0] = 0;
                            buf[idx + 1] = 0;
                            buf[idx + 2] = 0;
                            buf[idx + 3] = 0;
                            continue;
                        }

                        // Spill decontamination: subtract background green contribution (1 - alpha)
                        float gClean = g;
                        if (greenExcess > 0.01f)
                        {
                            float debg = (g - (1f - alpha) * 0.96f) / Math.Max(alpha, 0.18f);
                            gClean = Math.Min(Math.Max(debg, 0f), maxRB * 0.96f);
                        }

                        // Also gently lift R/B on semi-transparent outline edges only slightly to avoid dark halo
                        float rClean = r;
                        float bClean = b;
                        if (alpha < 0.98f && greenExcess > 0.045f)
                        {
                            float inv = Math.Min(1f / Math.Max(alpha, 0.35f), 1.65f);
                            rClean = Math.Min(r * inv, 1f);
                            bClean = Math.Min(b * inv, 1f);
                            // Keep dark outlines warm-dark rather than bright
                            if (maxRB < 0.22f)
                            {
                                rClean = r;
                                bClean = b;
                                gClean = Math.Min(gClean, maxRB * 0.85f);
                            }
                        }

                        buf[idx + 0] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, bClean)) * 255f);
                        buf[idx + 1] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, gClean)) * 255f);
                        buf[idx + 2] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, rClean)) * 255f);
                        buf[idx + 3] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, alpha)) * 255f);

                        if (buf[idx + 3] >= 24)
                            solidMask[y * mw + x] = 1;
                    }
                }

                // Step 2: Keep largest connected component (removes stray JPG speckles)
                int[] comp = new int[mw * mh];
                int bestComp = 0;
                int bestCount = 0;
                int curComp = 0;
                var q = new Queue<int>();
                int[] dx = { -1, 1, 0, 0 };
                int[] dy = { 0, 0, -1, 1 };

                for (int i = 0; i < solidMask.Length; i++)
                {
                    if (solidMask[i] == 0 || comp[i] != 0) continue;
                    curComp++;
                    int count = 0;
                    comp[i] = curComp;
                    q.Enqueue(i);
                    while (q.Count > 0)
                    {
                        int p = q.Dequeue();
                        count++;
                        int px = p % mw;
                        int py = p / mw;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = px + dx[k];
                            int ny = py + dy[k];
                            if (nx < 0 || nx >= mw || ny < 0 || ny >= mh) continue;
                            int ni = ny * mw + nx;
                            if (solidMask[ni] != 0 && comp[ni] == 0)
                            {
                                comp[ni] = curComp;
                                q.Enqueue(ni);
                            }
                        }
                    }
                    if (count > bestCount)
                    {
                        bestCount = count;
                        bestComp = curComp;
                    }
                }

                int minX = mw, minY = mh, maxX = -1, maxY = -1;
                for (int y = 0; y < mh; y++)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < mw; x++)
                    {
                        int p = y * mw + x;
                        int idx = rowOff + x * 4;
                        if (comp[p] != bestComp)
                        {
                            // Keep soft anti-alias 1px halo directly adjacent to bestComp
                            bool adj = false;
                            if (buf[idx + 3] > 0)
                            {
                                for (int oy = -1; oy <= 1 && !adj; oy++)
                                    for (int ox = -1; ox <= 1 && !adj; ox++)
                                    {
                                        int nx = x + ox, ny = y + oy;
                                        if (nx >= 0 && nx < mw && ny >= 0 && ny < mh && comp[ny * mw + nx] == bestComp)
                                            adj = true;
                                    }
                            }
                            if (!adj)
                            {
                                buf[idx + 0] = 0;
                                buf[idx + 1] = 0;
                                buf[idx + 2] = 0;
                                buf[idx + 3] = 0;
                                continue;
                            }
                        }

                        if (buf[idx + 3] > 8)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                cell.UnlockBits(data);

                if (maxX < minX || maxY < minY)
                    throw new InvalidOperationException("Empty extraction for " + outputPath);

                int cropW = maxX - minX + 1;
                int cropH = maxY - minY + 1;
                int outW = cropW + pad * 2;
                int outH = cropH + pad * 2;

                using (var cropped = new Bitmap(outW, outH, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(cropped))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImage(cell, new Rectangle(pad, pad, cropW, cropH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);
                    }
                    if (flipX)
                        cropped.RotateFlip(RotateFlipType.RotateNoneFlipX);

                    Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                    cropped.Save(outputPath, ImageFormat.Png);
                    return string.Format("{0}: {1}x{2} (flipX={3})", Path.GetFileName(outputPath), outW, outH, flipX);
                }
            }
        }
    }

    public static string ExtractCell(
        string sourcePath,
        int rows, int cols,
        int row, int col,
        bool flipX,
        int pad,
        string outputPath)
    {
        using (var src = new Bitmap(sourcePath))
        {
            int cw = src.Width / cols;
            int ch = src.Height / rows;
            int x0 = col * cw + (col > 0 ? 2 : 0);
            int y0 = row * ch + (row > 0 ? 2 : 0);
            int w = ((col == cols - 1) ? (src.Width - col * cw) : cw) - (col > 0 ? 2 : 0) - (col < cols - 1 ? 2 : 0);
            int h = ((row == rows - 1) ? (src.Height - row * ch) : ch) - (row > 0 ? 2 : 0) - (row < rows - 1 ? 2 : 0);
            return ExtractRegion(sourcePath, x0, y0, w, h, flipX, pad, outputPath);
        }
    }

    // Trims a standalone protruding neck collar below a head's crisp chin outline (preserving exact alpha).
    public static void TrimBelowRow(string pngPath, int maxKeepRow, int padBottom)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int keepH = Math.Min(src.Height, maxKeepRow);
            int outH = keepH + padBottom;
            using (var dst = new Bitmap(src.Width, outH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(dst))
                {
                    g.Clear(Color.Transparent);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage(src, new Rectangle(0, 0, src.Width, keepH), new Rectangle(0, 0, src.Width, keepH), GraphicsUnit.Pixel);
                }
                dst.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Softly feathers the buried internal socket cap (and strips harsh dark cutout outline at the joint)
    // so limbs, wings, and tail blend organically into the red torso with zero "paper-doll" seam ring.
    // edgeMode: 0 = top cap (legs), 1 = left root cap (tail), 2 = bottom-left shoulder cap (wings)
    public static void FeatherInternalSocket(string pngPath, int edgeMode, float depthFrac)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width;
            int h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            // Find opaque bounds inside the image
            int minX = w, maxX = 0, minY = h, maxY = 0;
            for (int y = 0; y < h; y++)
            {
                int ro = y * stride;
                for (int x = 0; x < w; x++)
                {
                    if (buf[ro + x * 4 + 3] > 20)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            float bw = Math.Max(1, maxX - minX);
            float bh = Math.Max(1, maxY - minY);

            for (int y = minY; y <= maxY; y++)
            {
                int ro = y * stride;
                float ny = (y - minY) / bh; // 0 = top, 1 = bottom
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = ro + x * 4;
                    byte a = buf[idx + 3];
                    if (a == 0) continue;

                    float nx = (x - minX) / bw; // 0 = left, 1 = right
                    float d; // 0 at buried socket rim -> 1 past feather zone
                    if (edgeMode == 0)
                    {
                        // Top cap of leg (avoid touching lower paw/claws)
                        d = ny / depthFrac;
                    }
                    else if (edgeMode == 1)
                    {
                        // Left pelvis root of tail
                        d = nx / depthFrac;
                    }
                    else
                    {
                        // Bottom-left shoulder root of wing
                        float distCorner = (float)Math.Sqrt(nx * nx + (1f - ny) * (1f - ny));
                        d = distCorner / depthFrac;
                    }

                    if (d < 1f)
                    {
                        float t = Math.Max(0f, Math.Min(1f, d));
                        float smooth = t * t * (3f - 2f * t);

                        // Also suppress dark ink outline pixels specifically inside the buried cap
                        float r = buf[idx + 2] / 255f;
                        float g = buf[idx + 1] / 255f;
                        float b = buf[idx + 0] / 255f;
                        float luma = 0.299f * r + 0.587f * g + 0.114f * b;
                        if (luma < 0.26f && t < 0.72f)
                        {
                            // Dissolve the dark cutout outline right at the buried cap edge
                            smooth *= Math.Max(0f, (t - 0.25f) / 0.47f);
                        }

                        buf[idx + 3] = (byte)Math.Round(a * smooth);
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    // Generates a vivid hand-painted open-mouth interior + tongue overlay for Adult Expressive Attack & Eat
    // so opening the jaw clearly reveals the fiery dark-crimson mouth cavity & warm tongue right behind the fangs.
    public static void GenerateAdultMouthInterior(string outPath)
    {
        const int w = 256, h = 192;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Main dark-crimson inner mouth cavity shaped to sit cleanly under upper snout and above lower jaw
            using (var mouthPath = new GraphicsPath())
            {
                mouthPath.AddBezier(
                    new PointF(28, 46),
                    new PointF(108, 22),
                    new PointF(212, 34),
                    new PointF(228, 72));
                mouthPath.AddBezier(
                    new PointF(228, 72),
                    new PointF(218, 152),
                    new PointF(110, 174),
                    new PointF(34, 118));
                mouthPath.AddBezier(
                    new PointF(34, 118),
                    new PointF(18, 92),
                    new PointF(18, 62),
                    new PointF(28, 46));
                mouthPath.CloseFigure();

                using (var bgBrush = new LinearGradientBrush(
                    new PointF(128, 25), new PointF(128, 170),
                    Color.FromArgb(255, 72, 10, 14),
                    Color.FromArgb(255, 138, 22, 24)))
                {
                    g.FillPath(bgBrush, mouthPath);
                }

                // Warm inner fiery throat glow at back of mouth
                g.SetClip(mouthPath);
                using (var throatPath = new GraphicsPath())
                {
                    throatPath.AddEllipse(125, 42, 110, 96);
                    using (var pgb = new PathGradientBrush(throatPath))
                    {
                        pgb.CenterColor = Color.FromArgb(195, 255, 138, 32);
                        pgb.SurroundColors = new[] { Color.FromArgb(0, 140, 18, 16) };
                        g.FillPath(pgb, throatPath);
                    }
                }

                // Cute rounded dragon tongue resting on the lower jaw floor
                using (var tongueBrush = new LinearGradientBrush(
                    new PointF(120, 96), new PointF(120, 168),
                    Color.FromArgb(255, 246, 98, 86),
                    Color.FromArgb(255, 198, 42, 46)))
                {
                    g.FillEllipse(tongueBrush, 42, 98, 152, 74);
                }
                using (var tongueHi = new SolidBrush(Color.FromArgb(115, 255, 176, 150)))
                {
                    g.FillEllipse(tongueHi, 68, 108, 86, 22);
                }

                // Crisp dark lower lip / inner rim outline matching Fire Dragon ink weight
                g.ResetClip();
                using (var rimPen = new Pen(Color.FromArgb(255, 58, 12, 10), 7f))
                {
                    rimPen.LineJoin = LineJoin.Round;
                    g.DrawPath(rimPen, mouthPath);
                }

                // Lower red chin lip curve underneath the mouth cavity
                using (var lipPen = new Pen(Color.FromArgb(255, 226, 36, 22), 11f))
                {
                    lipPen.StartCap = LineCap.Round;
                    lipPen.EndCap = LineCap.Round;
                    g.DrawBezier(lipPen, new PointF(34, 122), new PointF(98, 176), new PointF(192, 168), new PointF(224, 96));
                }
                using (var chinOutPen = new Pen(Color.FromArgb(255, 56, 12, 10), 5.5f))
                {
                    chinOutPen.StartCap = LineCap.Round;
                    chinOutPen.EndCap = LineCap.Round;
                    g.DrawBezier(chinOutPen, new PointF(30, 127), new PointF(96, 184), new PointF(198, 175), new PointF(229, 98));
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            bmp.Save(outPath, ImageFormat.Png);
        }
    }

    // Generates pixel-registered EyelidHalf and EyelidClosed overlays matching the exact Head canvas.
    // Eye region is specified in normalized head coordinates (0..1 from top-left).
    public static void GenerateEyelids(
        string headPath,
        float eyeCx, float eyeCy, float eyeRx, float eyeRy,
        float eyeAngleDeg,
        Color lidTopColor, Color lidBotColor, Color lashColor,
        string halfOutPath, string closedOutPath)
    {
        using (var head = new Bitmap(headPath))
        {
            int w = head.Width;
            int h = head.Height;
            float cx = eyeCx * w;
            float cy = eyeCy * h;
            float rx = eyeRx * w;
            float ry = eyeRy * h;

            // Closed eyelid (peaceful curved red lid covering entire eye + crisp curved closed lash line)
            using (var closed = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(closed))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.10f, -ry * 1.12f, rx * 2.20f, ry * 2.24f);
                using (var brush = new LinearGradientBrush(
                    new PointF(0, -ry * 1.1f), new PointF(0, ry * 1.1f),
                    lidTopColor, lidBotColor))
                {
                    g.FillEllipse(brush, eyeRect);
                }

                // Subtle specular highlight on top of eyelid
                using (var hiBrush = new SolidBrush(Color.FromArgb(65, 255, 195, 110)))
                {
                    g.FillEllipse(hiBrush, -rx * 0.55f, -ry * 0.72f, rx * 1.10f, ry * 0.45f);
                }

                // Crisp dark curved closed lash line (happy/relaxed downward-smiling arc)
                using (var lashPen = new Pen(lashColor, Math.Max(3.5f, rx * 0.14f)))
                {
                    lashPen.StartCap = LineCap.Round;
                    lashPen.EndCap = LineCap.Round;
                    var pts = new PointF[]
                    {
                        new PointF(-rx * 0.92f, ry * 0.08f),
                        new PointF(-rx * 0.30f, ry * 0.36f),
                        new PointF( rx * 0.35f, ry * 0.32f),
                        new PointF( rx * 0.94f, -ry * 0.04f)
                    };
                    g.DrawCurve(lashPen, pts, 0.5f);
                }

                closed.Save(closedOutPath, ImageFormat.Png);
            }

            // Half-blink eyelid (covers top 58% of eye with soft curved upper lid)
            using (var half = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(half))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.08f, -ry * 1.12f, rx * 2.16f, ry * 2.24f);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(eyeRect);
                    g.SetClip(path);
                    using (var brush = new LinearGradientBrush(
                        new PointF(0, -ry * 1.12f), new PointF(0, ry * 0.15f),
                        lidTopColor, lidBotColor))
                    {
                        g.FillRectangle(brush, -rx * 1.2f, -ry * 1.2f, rx * 2.4f, ry * 1.32f);
                    }
                    g.ResetClip();
                }

                using (var lashPen = new Pen(lashColor, Math.Max(3.2f, rx * 0.12f)))
                {
                    lashPen.StartCap = LineCap.Round;
                    lashPen.EndCap = LineCap.Round;
                    var pts = new PointF[]
                    {
                        new PointF(-rx * 0.95f, ry * 0.05f),
                        new PointF(0f, ry * 0.18f),
                        new PointF( rx * 0.95f, -ry * 0.02f)
                    };
                    g.DrawCurve(lashPen, pts, 0.45f);
                }

                half.Save(halfOutPath, ImageFormat.Png);
            }
        }
    }
}
"@

$repo = "d:\DragonIslandReborn\DragonIslandReborn"
$gen = Join-Path $repo "Tools\ArtSources\FireDragon\Generated"
$adultOut = Join-Path $repo "Assets\Art\Dragons\Fire\Textures\Adult"
$babyOut = Join-Path $repo "Assets\Art\Dragons\Fire\Textures\Baby"

$adultCore = Join-Path $gen "adult_parts_core.jpg"
$adultLimbs = Join-Path $gen "adult_parts_limbs.jpg"
$babyCore = Join-Path $gen "baby_parts_core.jpg"
$babyLimbs = Join-Path $gen "baby_parts_limbs.jpg"

Write-Output "=== Extracting Adult Fire Dragon Parts ==="
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 0, 0, $false, 8, (Join-Path $adultOut "Adult_Torso.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 0, 1, $false, 8, (Join-Path $adultOut "Adult_HeadUpper.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 1, 0, $false, 8, (Join-Path $adultOut "Adult_JawLower.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 1, 1, $false, 8, (Join-Path $adultOut "Adult_Tail.png")))

Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 0, $false, 8, (Join-Path $adultOut "Adult_WingNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 1, $true,  8, (Join-Path $adultOut "Adult_WingFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 2, $false, 8, (Join-Path $adultOut "Adult_ForeLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 0, $false, 8, (Join-Path $adultOut "Adult_ForeLegFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 1, $false, 8, (Join-Path $adultOut "Adult_HindLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 2, $false, 8, (Join-Path $adultOut "Adult_HindLegFar.png")))

# Seamless internal socket feathering (dissolves dark cutout rings where limbs/wings/tail meet red torso)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $adultOut "Adult_ForeLegNear.png"), 0, 0.24)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $adultOut "Adult_HindLegNear.png"), 0, 0.22)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $adultOut "Adult_WingNear.png"),    2, 0.24)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $adultOut "Adult_Tail.png"),        1, 0.16)
[FireDragonPartExtractor]::GenerateAdultMouthInterior((Join-Path $adultOut "Adult_MouthInterior.png"))

Write-Output "=== Extracting Baby Fire Dragon Parts ==="
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyCore, 2, 2, 0, 0, $false, 8, (Join-Path $babyOut "Baby_Torso.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyCore, 2, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_Head.png")))
# Trim standalone collar lump below Baby's crisp chin outline (row 341) for seamless neck nesting
[FireDragonPartExtractor]::TrimBelowRow((Join-Path $babyOut "Baby_Head.png"), 341, 8)
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyCore, 2, 2, 1, 0, $false, 8, (Join-Path $babyOut "Baby_JawOpen.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyCore, 2, 2, 1, 1, $false, 8, (Join-Path $babyOut "Baby_Tail.png")))

Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbs, 0,   0, 460, 420, $false, 8, (Join-Path $babyOut "Baby_WingNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbs, 462, 0, 460, 420, $true,  8, (Join-Path $babyOut "Baby_WingFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbs, 920, 0, 344, 420, $true,  8, (Join-Path $babyOut "Baby_ForeLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbs, 2, 3, 1, 0, $false, 8, (Join-Path $babyOut "Baby_ForeLegFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbs, 2, 3, 1, 1, $true,  8, (Join-Path $babyOut "Baby_HindLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbs, 2, 3, 1, 2, $true,  8, (Join-Path $babyOut "Baby_HindLegFar.png")))

[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $babyOut "Baby_ForeLegNear.png"), 0, 0.26)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $babyOut "Baby_HindLegNear.png"), 0, 0.24)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $babyOut "Baby_WingNear.png"),    2, 0.24)
[FireDragonPartExtractor]::FeatherInternalSocket((Join-Path $babyOut "Baby_Tail.png"),        1, 0.18)

Write-Output "=== Generating Eyelid Overlays ==="
# Measured directly against Adult_HeadUpper & Baby_Head contact sheet for 100% eye seal.
[FireDragonPartExtractor]::GenerateEyelids(
    (Join-Path $adultOut "Adult_HeadUpper.png"),
    0.456, 0.556, 0.104, 0.128, -24.0,
    [System.Drawing.Color]::FromArgb(255, 244, 62, 26),
    [System.Drawing.Color]::FromArgb(255, 198, 22, 16),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $adultOut "Adult_EyelidHalf.png"),
    (Join-Path $adultOut "Adult_EyelidClosed.png"))

[FireDragonPartExtractor]::GenerateEyelids(
    (Join-Path $babyOut "Baby_Head.png"),
    0.576, 0.590, 0.150, 0.216, -6.0,
    [System.Drawing.Color]::FromArgb(255, 248, 66, 28),
    [System.Drawing.Color]::FromArgb(255, 206, 24, 18),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $babyOut "Baby_EyelidHalf.png"),
    (Join-Path $babyOut "Baby_EyelidClosed.png"))

Write-Output "Done extracting all Fire Dragon rig parts."
