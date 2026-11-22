# Deterministic chroma-key extraction, true split-jaw & plump chibi sculpting pipeline for FIRE-RIG-001
# Provenance: Extracts modular RGBA parts from Tools/ArtSources/FireDragon/Generated/*.jpg
# into Assets/Art/Dragons/Fire/Textures/{Adult,Baby}/*.png with spill suppression & socket feathering.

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
                        if (greenExcess <= 0.045f) alpha = 1f;
                        else if (greenExcess >= 0.42f) alpha = 0f;
                        else
                        {
                            float t = (greenExcess - 0.045f) / (0.42f - 0.045f);
                            alpha = 1f - t * t * (3f - 2f * t);
                        }

                        if (alpha <= 0.01f)
                        {
                            buf[idx + 0] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0;
                            continue;
                        }

                        float gClean = g;
                        if (greenExcess > 0.01f)
                        {
                            float debg = (g - (1f - alpha) * 0.96f) / Math.Max(alpha, 0.18f);
                            gClean = Math.Min(Math.Max(debg, 0f), maxRB * 0.96f);
                        }

                        float rClean = r, bClean = b;
                        if (alpha < 0.98f && greenExcess > 0.045f)
                        {
                            float inv = Math.Min(1f / Math.Max(alpha, 0.35f), 1.65f);
                            rClean = Math.Min(r * inv, 1f);
                            bClean = Math.Min(b * inv, 1f);
                            if (maxRB < 0.22f)
                            {
                                rClean = r; bClean = b;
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

                // Keep largest connected component
                int[] comp = new int[mw * mh];
                int bestComp = 0, bestCount = 0, curComp = 0;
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
                        int px = p % mw, py = p / mw;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = px + dx[k], ny = py + dy[k];
                            if (nx < 0 || nx >= mw || ny < 0 || ny >= mh) continue;
                            int ni = ny * mw + nx;
                            if (solidMask[ni] != 0 && comp[ni] == 0)
                            {
                                comp[ni] = curComp;
                                q.Enqueue(ni);
                            }
                        }
                    }
                    if (count > bestCount) { bestCount = count; bestComp = curComp; }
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
                                buf[idx + 0] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0;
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

    // Splits Baby open-mouth head cleanly along the upper lip curve into TRUE Baby_HeadUpper (no lower jaw!).
    public static void CarveBabyUpperHead(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int w = src.Width, h = src.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = src.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            // Smooth upper-lip carve following Baby's actual smile curve while preserving the full round cheek on the right!
            // Snout bottom nx=0.08 -> ny=0.73, mid-lip nx=0.34 -> ny=0.75, mouth corner nx=0.52 -> ny=0.69, round cheek nx=0.78 -> ny=0.84
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                int ro = y * stride;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float lipY;
                    if (nx < 0.34f)
                    {
                        float t = nx / 0.34f;
                        lipY = 0.725f + (float)Math.Sin(t * Math.PI * 0.5) * 0.025f;
                    }
                    else if (nx < 0.54f)
                    {
                        float t = (nx - 0.34f) / 0.20f;
                        float s = t * t * (3f - 2f * t);
                        lipY = 0.750f - s * 0.060f;
                    }
                    else if (nx < 0.78f)
                    {
                        float t = (nx - 0.54f) / 0.24f;
                        float s = t * t * (3f - 2f * t);
                        lipY = 0.690f + s * 0.165f;
                    }
                    else
                    {
                        lipY = 0.855f + ((nx - 0.78f) / 0.22f) * 0.08f;
                    }

                    // Crisp 2px anti-aliased cut strictly below the upper lip so the open jaw shows cleanly without white fuzz!
                    if (ny > lipY)
                    {
                        float excess = (ny - lipY) * h;
                        if (excess > 2.2f)
                        {
                            buf[ro + x * 4 + 3] = 0;
                        }
                        else
                        {
                            float keep = 1f - excess / 2.2f;
                            buf[ro + x * 4 + 3] = (byte)Math.Round(buf[ro + x * 4 + 3] * keep);
                        }
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            src.UnlockBits(data);

            // Re-crop tightly with 8px pad
            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (src.GetPixel(x, y).A > 10)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            int cw = maxX - minX + 1, ch = maxY - minY + 1;
            using (var cropped = new Bitmap(cw + 16, ch + 16, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(cropped))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(src, new Rectangle(8, 8, cw, ch), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
                cropped.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Trims sharp pointed left artifact on Baby lower jaw into a smooth adorable rounded baby chin.
    public static void SmoothBabyJawLeftTip(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((float)x / w < 0.08f && (float)y / h < 0.45f)
                        bmp.SetPixel(x, y, Color.Transparent);
                }
            }
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    // Trims standalone collar plug below Baby_HeadClosed chin outline cleanly.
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

    // Sculpts Baby_Torso into a smooth, adorable, plump upright teardrop/pear body
    // matching fire_dragon_baby_design_sheet.jpg (keeps belly WIDE and chubby while smoothing the rear hump).
    public static void SculptPlumpBabyTorso(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int sw = src.Width, sh = src.Height;
            int dw = (int)Math.Round(sw * 0.88f);
            int dh = sh;
            using (var dst = new Bitmap(dw, dh, PixelFormat.Format32bppArgb))
            {
                var sData = src.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var dData = dst.LockBits(new Rectangle(0, 0, dw, dh), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] sb = new byte[sData.Stride * sh];
                byte[] db = new byte[dData.Stride * dh];
                Marshal.Copy(sData.Scan0, sb, 0, sb.Length);

                // Pivot at xPivot = 46% of src width (belly/chest seam):
                // Left side (belly) maps 1:1 (stays wide, plump & round!),
                // Right side (red back) smoothly compresses horizontally into a cute plump rounded teardrop!
                float pivot = sw * 0.46f;
                float dstRight = dw - pivot;
                float srcRight = sw - pivot;

                for (int y = 0; y < dh; y++)
                {
                    int dro = y * dData.Stride;
                    int sro = y * sData.Stride;
                    for (int x = 0; x < dw; x++)
                    {
                        float sx;
                        if (x <= pivot)
                        {
                            sx = x;
                        }
                        else
                        {
                            float t = (x - pivot) / Math.Max(1f, dstRight);
                            // Gentle ease pulls the sticking-out hump cleanly inward while keeping round red back shading
                            sx = pivot + t * srcRight;
                        }

                        int ix = Math.Max(0, Math.Min(sw - 2, (int)Math.Floor(sx)));
                        float fx = sx - ix;
                        int i0 = sro + ix * 4;
                        int i1 = i0 + 4;
                        int di = dro + x * 4;
                        for (int c = 0; c < 4; c++)
                            db[di + c] = (byte)Math.Round(sb[i0 + c] * (1f - fx) + sb[i1 + c] * fx);
                    }
                }

                Marshal.Copy(db, 0, dData.Scan0, db.Length);
                src.UnlockBits(sData);
                dst.UnlockBits(dData);
                dst.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Replaces the image-generator's flat sliced-oval neck cap with a 100% SOLID OPAQUE extended neck plug
    // (dragon-skeletal-animation.md §1.1: "Vẽ dư phần gốc cổ... để chúng vẫn phủ nhau khi xoay").
    // Never erases the neck into a transparent hole! Extends the canvas upward so the solid crimson/gold neck
    // reaches deep inside the skull behind HeadClosed/HeadUpper (bound to Head bone -> 0% chance of neck gap!).
    public static void BuildSolidExtendedNeck(string pngPath, float capBottomFrac, int extendPx, byte fillR, byte fillG, byte fillB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int sw = src.Width, sh = src.Height;
            int outH = sh + extendPx;

            // Find vertical content bounds of src
            int minY = sh, maxY = 0;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    if (src.GetPixel(x, y).A > 20)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }

            int bh = Math.Max(1, maxY - minY);
            // Row just below the image-generator's artificial flat oval cut cap
            int cleanRow = Math.Min(maxY - 2, minY + (int)Math.Round(bh * capBottomFrac));

            // Find horizontal span of the neck column at cleanRow (leftmost & rightmost opaque pixels in the neck half)
            int neckLeft = sw, neckRight = 0;
            int maxNeckSearchX = (int)(sw * 0.70f);
            for (int x = 0; x < maxNeckSearchX; x++)
            {
                if (src.GetPixel(x, cleanRow).A > 180)
                {
                    if (x < neckLeft) neckLeft = x;
                    if (x > neckRight) neckRight = x;
                }
            }
            if (neckRight <= neckLeft + 8)
            {
                neckLeft = (int)(sw * 0.16f);
                neckRight = (int)(sw * 0.48f);
            }

            // Sample clean horizontal color profile across the neck at cleanRow (smoothly ignoring dark outlines at far edges)
            Color[] colProfile = new Color[sw];
            for (int x = 0; x < sw; x++)
            {
                Color c = src.GetPixel(x, cleanRow);
                // Keep golden belly tint on front-left of neck, rich crimson across body of neck, dark crimson near back
                colProfile[x] = c;
            }

            using (var dst = new Bitmap(sw, outH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(dst))
                {
                    g.Clear(Color.Transparent);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    // Draw original torso shifted DOWN by extendPx so extra solid neck fits above!
                    g.DrawImage(src, new Rectangle(0, extendPx, sw, sh), new Rectangle(0, 0, sw, sh), GraphicsUnit.Pixel);
                }

                int cleanRowDst = cleanRow + extendPx;
                int topPlugY = Math.Max(8, cleanRowDst - (int)(bh * capBottomFrac) - (int)(extendPx * 0.72f));
                float plugH = Math.Max(1f, cleanRowDst - topPlugY);
                float neckCx = (neckLeft + neckRight) * 0.5f;
                float neckHalfW = Math.Max(8f, (neckRight - neckLeft) * 0.5f);

                // First: erase ONLY the artificial flat oval cap strictly above cleanRowDst (keeping dorsal spikes on the far right if below neck top)
                for (int y = 0; y < cleanRowDst; y++)
                {
                    for (int x = 0; x < sw; x++)
                    {
                        if (x <= neckRight + 24)
                            dst.SetPixel(x, y, Color.Transparent);
                    }
                }

                // Second: paint a 100% SOLID OPAQUE organic rounded neck extension rising upward from cleanRowDst to topPlugY!
                for (int y = topPlugY; y <= cleanRowDst; y++)
                {
                    float tUp = (cleanRowDst - y) / plugH; // 0 at cleanRowDst -> 1 at top of rounded skull plug
                    // Gently narrow slightly as neck rises into skull so it NEVER peeks wider than the head/cheek!
                    float widthScale = tUp < 0.62f
                        ? (0.98f - tUp * 0.14f)
                        : (0.893f * (float)Math.Sqrt(Math.Max(0.02f, 1f - Math.Pow((tUp - 0.62f) / 0.38f, 2))));
                    // Slight natural forward-left tilt as neck rises into head
                    float cx = neckCx - tUp * (neckHalfW * 0.12f);
                    float hw = neckHalfW * widthScale;

                    int x0 = Math.Max(0, (int)Math.Floor(cx - hw));
                    int x1 = Math.Min(sw - 1, (int)Math.Ceiling(cx + hw));

                    for (int x = x0; x <= x1; x++)
                    {
                        float u = (x - (cx - hw)) / Math.Max(1f, 2f * hw); // 0 = front-left edge, 1 = back-right edge
                        int sampleX = Math.Max(neckLeft + 3, Math.Min(neckRight - 3, (int)Math.Round(neckLeft + u * (neckRight - neckLeft))));
                        Color baseC = colProfile[sampleX];

                        // Smoothly transition front golden belly plates into warm crimson inside upper skull plug
                        float crimsonBlend = tUp < 0.22f ? 0f : Math.Min(1f, (tUp - 0.22f) / 0.42f);
                        // Crisp thin natural 3px outline matching the artwork's line weight (tUp < 0.58)
                        bool isSideOutline = (u < 0.026f || u > 0.974f) && tUp < 0.58f;
                        int r, g2, b2;
                        if (isSideOutline)
                        {
                            r = 58; g2 = 14; b2 = 10;
                        }
                        else
                        {
                            // Subtle depth shading toward the back of neck & underside of chin
                            float shade = 1.0f - tUp * 0.12f - (u > 0.72f ? (u - 0.72f) * 0.45f : 0f);
                            r = (int)Math.Round((baseC.R * (1f - crimsonBlend) + fillR * crimsonBlend) * shade);
                            g2 = (int)Math.Round((baseC.G * (1f - crimsonBlend) + fillG * crimsonBlend) * shade);
                            b2 = (int)Math.Round((baseC.B * (1f - crimsonBlend) + fillB * crimsonBlend) * shade);
                        }

                        r = Math.Max(0, Math.Min(255, r));
                        g2 = Math.Max(0, Math.Min(255, g2));
                        b2 = Math.Max(0, Math.Min(255, b2));
                        dst.SetPixel(x, y, Color.FromArgb(255, r, g2, b2));
                    }
                }

                // Softly blend the 4px seam right at cleanRowDst so there is zero horizontal line
                for (int dy = -2; dy <= 2; dy++)
                {
                    int y = cleanRowDst + dy;
                    if (y <= topPlugY || y >= outH - 1) continue;
                    for (int x = neckLeft + 3; x <= neckRight - 3; x++)
                    {
                        Color ca = dst.GetPixel(x, y - 1);
                        Color cb = dst.GetPixel(x, y);
                        Color cc = dst.GetPixel(x, y + 1);
                        if (ca.A > 200 && cb.A > 200 && cc.A > 200)
                        {
                            dst.SetPixel(x, y, Color.FromArgb(255,
                                (ca.R + cb.R * 2 + cc.R) / 4,
                                (ca.G + cb.G * 2 + cc.G) / 4,
                                (ca.B + cb.B * 2 + cc.B) / 4));
                        }
                    }
                }

                dst.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Prepares a near-side limb so it melts organically into the torso skin with ZERO plastic ball-joint,
    // ZERO milky-white highlight fog, and ZERO hard black line cutting across the top shoulder/hip!
    public static void PrepareSeamlessNearLimb(
        string pngPath,
        float cropTopFrac,
        float seamTopFrac,
        float widenX,
        float shortenY,
        byte torsoR, byte torsoG, byte torsoB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var raw = new Bitmap(ms))
        {
            int rw = raw.Width, rh = raw.Height;
            int minY = rh, maxY = 0;
            for (int y = 0; y < rh; y++)
                for (int x = 0; x < rw; x++)
                    if (raw.GetPixel(x, y).A > 20)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }

            int bh = Math.Max(1, maxY - minY);
            int cropStartY = minY + (int)Math.Round(bh * cropTopFrac);
            int keepH = Math.Max(16, rh - cropStartY);
            int dstW = Math.Max(16, (int)Math.Round(rw * widenX));
            int dstH = Math.Max(16, (int)Math.Round((keepH + 8) * shortenY));

            using (var bmp = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(raw, new Rectangle(0, 8, dstW, dstH - 8), new Rectangle(0, cropStartY, rw, keepH), GraphicsUnit.Pixel);
                }

                int w = bmp.Width, h = bmp.Height;
                var rect = new Rectangle(0, 0, w, h);
                var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                int bMinY = h, bMaxY = 0;
                for (int y = 0; y < h; y++)
                {
                    int ro = y * stride;
                    for (int x = 0; x < w; x++)
                        if (buf[ro + x * 4 + 3] > 20)
                        {
                            if (y < bMinY) bMinY = y;
                            if (y > bMaxY) bMaxY = y;
                        }
                }
                float nbh = Math.Max(1f, bMaxY - bMinY);

                for (int y = bMinY; y <= bMaxY; y++)
                {
                    float ny = (y - bMinY) / nbh;
                    if (ny > seamTopFrac + 0.14f) continue;
                    int ro = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = ro + x * 4;
                        byte a = buf[idx + 3];
                        if (a == 0) continue;

                        byte b = buf[idx + 0], g2 = buf[idx + 1], r = buf[idx + 2];
                        float luma = (0.299f * r + 0.587f * g2 + 0.114f * b) / 255f;

                        // 1. Suppress milky pale-pink/white specular ball highlights in the upper shoulder/hip zone
                        bool isPaleBallGlare = ny < seamTopFrac + 0.12f && (b > 58 && g2 > 68 && r > 170) && !(r > 210 && g2 > 140 && b < 75);
                        if (isPaleBallGlare)
                        {
                            float k = Math.Max(0f, Math.Min(1f, 1f - ny / (seamTopFrac + 0.12f)));
                            buf[idx + 2] = (byte)Math.Round(r * (1f - k * 0.85f) + torsoR * (k * 0.85f));
                            buf[idx + 1] = (byte)Math.Round(g2 * (1f - k * 0.85f) + torsoG * (k * 0.85f));
                            buf[idx + 0] = (byte)Math.Round(b * (1f - k * 0.85f) + torsoB * (k * 0.85f));
                        }

                        // 2. Recolor dark black top-rim outline ONLY inside the upper internal shoulder/hip seam
                        //    to rich torso crimson so there is NEVER a dark cut-out ring across the body!
                        if (ny < seamTopFrac && luma < 0.28f)
                        {
                            float k = 1f - ny / Math.Max(0.01f, seamTopFrac);
                            float blend = Math.Min(1f, k * 1.45f);
                            buf[idx + 2] = (byte)Math.Round(buf[idx + 2] * (1f - blend) + torsoR * blend);
                            buf[idx + 1] = (byte)Math.Round(buf[idx + 1] * (1f - blend) + torsoG * blend);
                            buf[idx + 0] = (byte)Math.Round(buf[idx + 0] * (1f - blend) + torsoB * blend);
                        }

                        // 3. Clean short crimson-matched alpha transition ONLY at the very top buried edge (ny < seamTopFrac * 0.65)
                        float fadeBand = seamTopFrac * 0.65f;
                        if (ny < fadeBand)
                        {
                            float t = Math.Max(0f, Math.Min(1f, ny / Math.Max(0.01f, fadeBand)));
                            float smooth = t * t * (3f - 2f * t);
                            buf[idx + 2] = (byte)Math.Round(buf[idx + 2] * t + torsoR * (1f - t));
                            buf[idx + 1] = (byte)Math.Round(buf[idx + 1] * t + torsoG * (1f - t));
                            buf[idx + 0] = (byte)Math.Round(buf[idx + 0] * t + torsoB * (1f - t));
                            buf[idx + 3] = (byte)Math.Round(a * smooth);
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                bmp.UnlockBits(data);
                bmp.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Softly feathers the buried internal socket cap so limbs, wings, and tail melt organically into the torso.
    // edgeMode: 0 = top cap (legs), 1 = left root cap (tail), 2 = bottom-left shoulder cap (wings), 3 = top neck cap (torso)
    public static void FeatherInternalSocket(string pngPath, int edgeMode, float depthFrac)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            int minX = w, maxX = 0, minY = h, maxY = 0;
            for (int y = 0; y < h; y++)
            {
                int ro = y * stride;
                for (int x = 0; x < w; x++)
                    if (buf[ro + x * 4 + 3] > 20)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            }
            float bw = Math.Max(1, maxX - minX);
            float bh = Math.Max(1, maxY - minY);

            for (int y = minY; y <= maxY; y++)
            {
                int ro = y * stride;
                float ny = (y - minY) / bh;
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = ro + x * 4;
                    byte a = buf[idx + 3];
                    if (a == 0) continue;

                    float nx = (x - minX) / bw;
                    float d;
                    if (edgeMode == 0 || edgeMode == 3)
                        d = ny / depthFrac;
                    else if (edgeMode == 1)
                        d = nx / depthFrac;
                    else
                        d = (float)Math.Sqrt(nx * nx + (1f - ny) * (1f - ny)) / depthFrac;

                    if (d < 1f)
                    {
                        float t = Math.Max(0f, Math.Min(1f, d));
                        float smooth = t * t * (3f - 2f * t);
                        float r = buf[idx + 2] / 255f;
                        float g = buf[idx + 1] / 255f;
                        float b = buf[idx + 0] / 255f;
                        float luma = 0.299f * r + 0.587f * g + 0.114f * b;
                        if (luma < 0.26f && t < 0.72f)
                            smooth *= Math.Max(0f, (t - 0.22f) / 0.50f);
                        buf[idx + 3] = (byte)Math.Round(a * smooth);
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    // Generates a clean dark-crimson inner mouth/throat backing that sits BEHIND HeadUpper and JawLower
    // so when the REAL lower jaw hinges open, there is never background bleed-through inside the mouth!
    public static void GenerateMouthBack(string outPath, bool warmFieryThroat)
    {
        const int w = 192, h = 160;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var path = new GraphicsPath())
            {
                path.AddEllipse(12, 12, w - 24, h - 24);
                using (var brush = new LinearGradientBrush(
                    new PointF(0, 12), new PointF(w, h - 12),
                    Color.FromArgb(255, 86, 12, 16),
                    Color.FromArgb(255, 52, 8, 12)))
                {
                    g.FillPath(brush, path);
                }
                if (warmFieryThroat)
                {
                    using (var glowPath = new GraphicsPath())
                    {
                        glowPath.AddEllipse(w * 0.45f, h * 0.22f, w * 0.42f, h * 0.52f);
                        using (var pgb = new PathGradientBrush(glowPath))
                        {
                            pgb.CenterColor = Color.FromArgb(165, 255, 118, 28);
                            pgb.SurroundColors = new[] { Color.FromArgb(0, 86, 12, 16) };
                            g.FillPath(pgb, glowPath);
                        }
                    }
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            bmp.Save(outPath, ImageFormat.Png);
        }
    }

    // Generates pixel-registered EyelidHalf and EyelidClosed overlays matching the exact Head canvas.
    public static void GenerateEyelids(
        string headPath,
        float eyeCx, float eyeCy, float eyeRx, float eyeRy,
        float eyeAngleDeg,
        Color lidTopColor, Color lidBotColor, Color lashColor,
        string halfOutPath, string closedOutPath)
    {
        using (var head = new Bitmap(headPath))
        {
            int w = head.Width, h = head.Height;
            float cx = eyeCx * w, cy = eyeCy * h;
            float rx = eyeRx * w, ry = eyeRy * h;

            using (var closed = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(closed))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.12f, -ry * 1.14f, rx * 2.24f, ry * 2.28f);
                using (var brush = new LinearGradientBrush(
                    new PointF(0, -ry * 1.1f), new PointF(0, ry * 1.1f),
                    lidTopColor, lidBotColor))
                    g.FillEllipse(brush, eyeRect);

                using (var hiBrush = new SolidBrush(Color.FromArgb(65, 255, 195, 110)))
                    g.FillEllipse(hiBrush, -rx * 0.55f, -ry * 0.72f, rx * 1.10f, ry * 0.45f);

                using (var lashPen = new Pen(lashColor, Math.Max(3.5f, rx * 0.14f)))
                {
                    lashPen.StartCap = LineCap.Round;
                    lashPen.EndCap = LineCap.Round;
                    g.DrawCurve(lashPen, new[]
                    {
                        new PointF(-rx * 0.92f, ry * 0.08f),
                        new PointF(-rx * 0.30f, ry * 0.36f),
                        new PointF( rx * 0.35f, ry * 0.32f),
                        new PointF( rx * 0.94f, -ry * 0.04f)
                    }, 0.5f);
                }
                closed.Save(closedOutPath, ImageFormat.Png);
            }

            using (var half = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(half))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.10f, -ry * 1.14f, rx * 2.20f, ry * 2.28f);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(eyeRect);
                    g.SetClip(path);
                    using (var brush = new LinearGradientBrush(
                        new PointF(0, -ry * 1.14f), new PointF(0, ry * 0.15f),
                        lidTopColor, lidBotColor))
                        g.FillRectangle(brush, -rx * 1.2f, -ry * 1.2f, rx * 2.4f, ry * 1.32f);
                    g.ResetClip();
                }

                using (var lashPen = new Pen(lashColor, Math.Max(3.2f, rx * 0.12f)))
                {
                    lashPen.StartCap = LineCap.Round;
                    lashPen.EndCap = LineCap.Round;
                    g.DrawCurve(lashPen, new[]
                    {
                        new PointF(-rx * 0.95f, ry * 0.05f),
                        new PointF(0f, ry * 0.18f),
                        new PointF( rx * 0.95f, -ry * 0.02f)
                    }, 0.45f);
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

$adultSplit  = Join-Path $gen "adult_split_head_torso.jpg"
$adultCore   = Join-Path $gen "adult_parts_core.jpg"
$adultLimbs  = Join-Path $gen "adult_parts_limbs.jpg"
$babySplit   = Join-Path $gen "baby_split_core.jpg"
$babyLimbsV2 = Join-Path $gen "baby_chubby_limbs.jpg"

Write-Output "=== Extracting True Split-Jaw + Seamless Closed-Smile Adult Fire Dragon Parts ==="
# Closed-smile approved head (used when jaw is closed: 100% seamless chin & smile!)
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 0, 1, $false, 8, (Join-Path $adultOut "Adult_HeadClosed.png")))
# True split-jaw upper head & articulated lower jaw w/ tongue (swapped in automatically when jaw opens > 4 deg!)
Write-Output ([FireDragonPartExtractor]::ExtractRegion($adultSplit,   0,   0, 585, 515, $false, 8, (Join-Path $adultOut "Adult_HeadUpper.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($adultSplit,   0, 515, 455, 505, $false, 8, (Join-Path $adultOut "Adult_JawLower.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($adultSplit, 465, 200, 555, 620, $false, 8, (Join-Path $adultOut "Adult_Torso.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultCore, 2, 2, 1, 1, $false, 8, (Join-Path $adultOut "Adult_Tail.png")))

Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 0, $false, 8, (Join-Path $adultOut "Adult_WingNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 1, $true,  8, (Join-Path $adultOut "Adult_WingFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 0, 2, $false, 8, (Join-Path $adultOut "Adult_ForeLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 0, $false, 8, (Join-Path $adultOut "Adult_ForeLegFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 1, $false, 8, (Join-Path $adultOut "Adult_HindLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($adultLimbs, 2, 3, 1, 2, $false, 8, (Join-Path $adultOut "Adult_HindLegFar.png")))

[FireDragonPartExtractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_ForeLegNear.png"), 0.17, 0.25, 1.00, 1.00, 218, 28, 22)
[FireDragonPartExtractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_HindLegNear.png"), 0.00, 0.20, 1.00, 1.00, 218, 28, 22)
# Adult_WingNear & Adult_Tail stay 100% SOLID OPAQUE (zero blurry alpha fog!) tucked cleanly behind Torso!
[FireDragonPartExtractor]::BuildSolidExtendedNeck((Join-Path $adultOut "Adult_Torso.png"), 0.215, 72, 218, 28, 22)
[FireDragonPartExtractor]::GenerateMouthBack((Join-Path $adultOut "Adult_MouthBack.png"), $true)

Write-Output "=== Extracting True Split-Jaw + Seamless Closed-Smile Baby Fire Dragon Parts ==="
$babyCore = Join-Path $gen "baby_parts_core.jpg"
Write-Output ([FireDragonPartExtractor]::ExtractCell($babySplit, 2, 2, 0, 0, $false, 8, (Join-Path $babyOut "Baby_Torso.png")))
[FireDragonPartExtractor]::SculptPlumpBabyTorso((Join-Path $babyOut "Baby_Torso.png"))
[FireDragonPartExtractor]::BuildSolidExtendedNeck((Join-Path $babyOut "Baby_Torso.png"), 0.155, 68, 232, 36, 24)

# Complete seamless adorable smiling Baby head (used when jaw is closed — ZERO missing chin or collar stub!)
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyCore, 2, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_HeadClosed.png")))
[FireDragonPartExtractor]::TrimBelowRow((Join-Path $babyOut "Baby_HeadClosed.png"), 330, 8)

# Split upper head & hinged lower jaw w/ tongue (swapped in automatically when Baby opens mouth to eat!)
Write-Output ([FireDragonPartExtractor]::ExtractCell($babySplit, 2, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_Head.png")))
[FireDragonPartExtractor]::CarveBabyUpperHead((Join-Path $babyOut "Baby_Head.png"))

Write-Output ([FireDragonPartExtractor]::ExtractCell($babySplit, 2, 2, 1, 0, $false, 8, (Join-Path $babyOut "Baby_JawOpen.png")))
[FireDragonPartExtractor]::SmoothBabyJawLeftTip((Join-Path $babyOut "Baby_JawOpen.png"))

Write-Output ([FireDragonPartExtractor]::ExtractCell($babySplit, 2, 2, 1, 1, $false, 8, (Join-Path $babyOut "Baby_Tail.png")))

# Chubby upright baby limbs & crisp wings from baby_chubby_limbs.jpg (1264x848)
Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbsV2,   0,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbsV2, 465,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractRegion($babyLimbsV2, 920,   0, 344, 420, $true,  8, (Join-Path $babyOut "Baby_ForeLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 0, $false, 8, (Join-Path $babyOut "Baby_ForeLegFar.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 1, $false, 8, (Join-Path $babyOut "Baby_HindLegNear.png")))
Write-Output ([FireDragonPartExtractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 2, $true,  8, (Join-Path $babyOut "Baby_HindLegFar.png")))

[FireDragonPartExtractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_ForeLegNear.png"), 0.08, 0.28, 1.18, 0.86, 232, 36, 24)
[FireDragonPartExtractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_HindLegNear.png"), 0.00, 0.22, 1.00, 1.00, 232, 36, 24)
# Baby_WingNear & Baby_Tail stay 100% SOLID OPAQUE tucked cleanly behind Torso!
[FireDragonPartExtractor]::GenerateMouthBack((Join-Path $babyOut "Baby_MouthBack.png"), $false)

Write-Output "=== Generating Eyelid Overlays ==="
# Aligned directly to Adult_HeadClosed & Baby_HeadClosed (eyes stay closed only during closed-mouth Blink/Rest/Sleep!)
[FireDragonPartExtractor]::GenerateEyelids(
    (Join-Path $adultOut "Adult_HeadClosed.png"),
    0.456, 0.556, 0.104, 0.128, -24.0,
    [System.Drawing.Color]::FromArgb(255, 244, 62, 26),
    [System.Drawing.Color]::FromArgb(255, 198, 22, 16),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $adultOut "Adult_EyelidHalf.png"),
    (Join-Path $adultOut "Adult_EyelidClosed.png"))

[FireDragonPartExtractor]::GenerateEyelids(
    (Join-Path $babyOut "Baby_HeadClosed.png"),
    0.576, 0.590, 0.150, 0.216, -6.0,
    [System.Drawing.Color]::FromArgb(255, 248, 66, 28),
    [System.Drawing.Color]::FromArgb(255, 206, 24, 18),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $babyOut "Baby_EyelidHalf.png"),
    (Join-Path $babyOut "Baby_EyelidClosed.png"))

Write-Output "Done extracting all true split-jaw & plump chibi Fire Dragon parts."
